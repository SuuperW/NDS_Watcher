using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;

namespace NDS_Watcher
{
	internal class UserType : FieldType
	{
		private static Dictionary<string, FieldType> knownTypes;
		private static Dictionary<string, string> typedefs = new();
		static UserType()
		{
			FieldType[] types = [
				Primitive_s64.Instance, Primitive_u64.Instance,
				Primitive_s32.Instance, Primitive_u32.Instance,
				Primitive_s16.Instance, Primitive_u16.Instance,
				Primitive_s8.Instance, Primitive_u8.Instance,
				Primitive_fx32.Instance,
			];
			knownTypes = new();
			foreach (FieldType t in types)
				knownTypes.Add(t.Name, t);
		}

		public static FieldType? GetType(string name)
		{
			if (name == "void*" || name == "code*")
				return Pointer.Void;

			if (name.EndsWith("*"))
			{
				FieldType? baseType = GetType(name.Substring(0, name.Length - 1));
				return baseType != null ? Pointer.Get(baseType) : null;
			}
			if (name.EndsWith("]"))
			{
				int index = name.IndexOf('[');
				if (index == -1) return null;
				string lengthStr = name.Substring(index + 1, name.IndexOf(']') - index - 1);
				if (int.TryParse(lengthStr, out int length))
				{
					FieldType? baseType = GetType(name.Substring(0, index));
					return baseType != null ? ArrayType.Get(baseType, length) : null;
				}
				else
				{
					return null;
				}
			}

			if (knownTypes.ContainsKey(name))
				return knownTypes[name];
			else if (typedefs.ContainsKey(name))
				return GetType(typedefs[name]);
			else
				return null;
		}

		public string Name { get; private set; }

		public int Size { get; private set; }

		public int Align { get; private set; } = -1; // Set me during parse.

		private Dictionary<string, Field> _fields;
		public Dictionary<string, Field> Fields => _fields;

		private Field? defaultReadField;
		public Func<IMemoryApi, int, string> Read => (m, a) => defaultReadField?.type.Read(m, a) ?? $"{Name} at {a:X8}";

		private UserType(string name, int size)
		{
			Name = name;
			Size = size;

			_fields = new();
		}

		private class PlaceholderUserType : FieldType
		{
			public required string Name { get; init; }

			/// <summary>
			/// Expected size.
			/// </summary>
			public required int Size { get; init; }

			public int Align => -1;

			public List<List<Field>> FieldsByLine = new();

			public Dictionary<string, Field> Fields => throw new NotImplementedException();

			public Func<IMemoryApi, int, string> Read => throw new NotImplementedException();
		}

		private enum ParsingStatus
		{
			NO_TYPE,
			READS,
			FIELDS
		}

		private static List<Field> GetFieldsOnLine(string line, string fileName)
		{
			List<Field> fields = new();
			string[] unionFields = line.Split(',');
			foreach (string uf in unionFields)
			{
				string tuf = uf.Trim();
				string[] parts = tuf.Split(' ');
				if (parts.Length != 2) throw new Exception($"Invalid type definition in {fileName}. Must have a single space per field. Field: {tuf}");

				string typeName = parts[0];
				string fieldName = parts[1];
				if (fieldName.Contains('{') || fieldName.Contains('}'))
					throw new Exception($"Invalid field name {fieldName}. Cannot contain any of {{}} or spaces.");

				// bit types require special handling
				if (typeName.Contains(":"))
				{
					string[] bfParts = typeName.Split(':');
					FieldType bfBase = GetType(bfParts[0]) ?? throw new Exception($"Invalid bitfield type {typeName} in {fileName}");
					int bitSize = int.Parse(bfParts[1]);

					Primitive_Bits bitType = Primitive_Bits.Get(bitSize, 0, bfBase.Size);
					fields.Add(new Field() { name = fieldName, offset = 0, type = bitType });
				}
				else
				{
					if (typeName.StartsWith("anonymousType"))
						typeName = $"{fileName}:{typeName}";
					FieldType? type = GetType(typeName);
					if (type != null)
					{
						fields.Add(new Field() { name = fieldName, offset = 0, type = type });
					}
					else
						throw new Exception($"Unknown type {typeName} in {fileName}");
				}
			}

			return fields;
		}

		private static void _LoadFromFile(string path, bool collectOnly)
		{
			string[] fileContents = File.ReadAllLines(path);
			string fileName = Path.GetFileName(path);

			int offset = 0;
			int bitsOffset = -1; // -1: last field was not bitfield

			ParsingStatus status = ParsingStatus.NO_TYPE;
			bool parsingEnum = false;
			string valueOrField = "";
			int fieldLinesToRead = -1;
			UserType current = null!;
			foreach (string line in fileContents)
			{
				string trimmed = line.Trim();
				if (status == ParsingStatus.NO_TYPE)
				{
					if (trimmed.Length != 0)
					{
						string[] parts = trimmed.Split(' ');
						string name;
						int size;
						if (parts.Length != 2)
						{
							if (parts.Length == 3 && parts[0] == "enum")
							{
								parsingEnum = true;
								name = parts[1];
								size = Convert.ToInt32(parts[2].Substring(2), 16);
							}
							else throw new Exception($"Invalid type definition in {path}. Type definition must begin with [enum] `name` `size`.");
						}
						else
						{
							parsingEnum = false;
							name = parts[0];
							size = Convert.ToInt32(parts[1].Substring(2), 16);
						}
						if (name.StartsWith("anonymousType"))
							name = $"{fileName}:{name}";

						// TODO: How should enums be handled?
						if (collectOnly)
						{
							knownTypes.Add(name, new PlaceholderUserType() { Name = name, Size = size });
						}
						else
						{
							current = new(name, size);
							knownTypes[current.Name] = current;
						}
						offset = 0;
						bitsOffset = 0;
						status = ParsingStatus.READS;
						valueOrField = parsingEnum ? "values " : "fields ";
					}
				}
				else if (status == ParsingStatus.READS)
				{
					if (trimmed.StartsWith(valueOrField))
					{
						status = ParsingStatus.FIELDS;
						string[] parts = trimmed.Split(' ');
						if (parts.Length != 2) throw new Exception($"Invalid type definition in {path}. Must specify number of fields.");
						fieldLinesToRead = int.Parse(parts[1]);
						continue;
					}
					if (trimmed == "reads" || collectOnly)
						continue;

					int index = trimmed.IndexOf(':');
					string readName;
					string readFormat;
					if (index == -1)
					{
						readName = "default";
						readFormat = trimmed;
					}
					else
					{
						readName = trimmed.Substring(0, index);
						readFormat = trimmed.Substring(index + 1);
					}

					if (current._fields.ContainsKey(readName)) throw new Exception($"Duplicate field name in {path}: {readName}");
					Field f = new() {
						name = readName,
						offset = 0,
						type = new UserTypeReadField(current) { format = readFormat, Name = readName }
					};
					if (readName == "default")
						current.defaultReadField = f;
					else
						current._fields.Add(readName, f);

				}
				else if (status == ParsingStatus.FIELDS)
				{
					if (fieldLinesToRead == 0)
					{
						// Expect a blank line.
						if (trimmed.Length != 0) throw new Exception($"Expected blank line after fields in {path}.");
						status = ParsingStatus.NO_TYPE;
						continue;
					}

					if (parsingEnum || collectOnly)
					{
						// For now, skip reading the values for enums.
					}
					else
					{
						List<Field> fields;
						fields = GetFieldsOnLine(trimmed, fileName);
						
						// alignment
						bool allBits = false;
						if (!fields.All(f => f.type is Primitive_Bits))
						{
							if (bitsOffset != 0)
								offset++;
							bitsOffset = 0;
							int maxSizeBytes = maxSizeBits / 8;

							int alignTo = Math.Min(4, maxSizeBytes);
							if (alignTo == 3) alignTo = 4;
							if (alignTo < 1) alignTo = 1;
							int alignMask = alignTo - 1;
							while ((offset & alignMask) != 0) offset++;
						}
						else
						{
							allBits = true;
						}

						foreach (Field f in fields)
						{
							Field fieldToAdd;
							if (f.type is Primitive_Bits pbField)
							{
								// For now, lets assume tight packing.
								fieldToAdd = new() {
									name = f.name,
									offset = offset,
									type = Primitive_Bits.Get(pbField.SizeBits, bitsOffset, pbField.Size)
								};
							}
							else
								fieldToAdd = new() { name = f.name, offset = offset, type = f.type };

							if (current._fields.ContainsKey(fieldToAdd.name))
								throw new Exception($"Duplicate field name {fieldToAdd.name} in type {current.Name}");
							current._fields.Add(fieldToAdd.name, fieldToAdd);
						}

						if (allBits)
						{
							bitsOffset += maxSizeBits;
							while (bitsOffset >= 8)
							{
								bitsOffset -= 8;
								offset++;
							}
						}
						else
						{
							offset += maxSizeBits / 8;
						}
					}

					fieldLinesToRead--;
					if (fieldLinesToRead == 0)
					{
						if (bitsOffset != 0) offset++;
						if (!collectOnly && !parsingEnum)
						{
							// struct sizes are wierd, I do not understand
							int alignTo = 4;
							if (alignTo == 3) alignTo = 4;
							if (alignTo < 1) alignTo = 1;
							int alignMask = alignTo - 1;
							int maxPossibleSize = offset;
							while ((maxPossibleSize & alignMask) != 0) maxPossibleSize++;

							if (maxPossibleSize < current.Size || offset > current.Size) throw new Exception($"Incorrect size for {current.Name} in {path}. Declared size is {current.Size}, computed size is {offset}");
						}
					}
				}
			}

			if (fieldLinesToRead != 0) throw new Exception($"Expected {fieldLinesToRead} more fields in {path}.");
		}

		private static void LoadTypedefs(string path)
		{
			string[] fileContents = File.ReadAllLines(path);
			foreach (string line in fileContents)
			{
				if (string.IsNullOrWhiteSpace(line)) continue;
				string trimmed = line.Trim();
				string[] parts = trimmed.Split(' ');
				if (parts.Length != 2) throw new Exception($"Invalid typedef {trimmed}");
				typedefs.Add(parts[1], parts[0]);
			}
		}

		private static void FinalizeType(FieldType type)
		{
			List<string> toRemove = new();
			List<Field> toAdd = new();
			foreach (var kvp in type.Fields)
			{
				string fname = kvp.Key;
				Field f = kvp.Value;
				if (f.type is PlaceholderUserType)
					f.type = GetType(fname)!;
				if (f.type is PlaceholderUserType || f.type == null)
					throw new Exception($"Missing type {fname}");

				if (fname.StartsWith("[]"))
				{
					toRemove.Add(fname);
					FinalizeType(f.type);

					foreach (var kvp2 in f.type.Fields)
					{
						Field childField = kvp2.Value;
						toAdd.Add(new()
						{
							name = childField.name,
							offset = f.offset + childField.offset,
							type = childField.type,
						});
					}
				}
			}

			foreach (string name in toRemove)
				type.Fields.Remove(name);
			foreach (Field f in toAdd)
				type.Fields.Add(f.name, f);
		}

		public static void LoadTypeLibrary(string directoryPath)
		{
			foreach (string path in Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories))
			{
				if (path.EndsWith("typedefs.txt"))
					LoadTypedefs(path);
				else
					_LoadFromFile(path, true);
			}
			foreach (string path in Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories))
			{
				if (!path.EndsWith("typedefs.txt"))
					_LoadFromFile(path, false);
			}

			foreach (var kvp in knownTypes)
			{
				FinalizeType(kvp.Value);
			}
		}
	}
}
