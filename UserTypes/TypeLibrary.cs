using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;
using BizHawk.Common.CollectionExtensions;
using NDS_Watcher.BuiltinTypes;

namespace NDS_Watcher
{
	public interface ITypeLibrary
	{
		public FieldType? GetType(string name);

		public IEnumerable<string> EnumerateTypeNames();
	}

	public class TypeLibrary : ITypeLibrary
	{
		private Dictionary<string, FieldType> knownTypes;
		private Dictionary<string, string> typedefs = new();

		public TypeLibrary(string directoryPath)
		{
			FieldType[] types = [
				Primitive_s64.Instance, Primitive_u64.Instance,
				Primitive_s32.Instance, Primitive_u32.Instance,
				Primitive_s16.Instance, Primitive_u16.Instance,
				Primitive_s8.Instance, Primitive_u8.Instance,
				Primitive_fx32.Instance, Primitive_fx16.Instance,
				Primitive_Void.Instance,
			];
			knownTypes = new();
			foreach (FieldType t in types)
				knownTypes.Add(t.Name, t);
			typedefs.Add("bool", "u8");

			string typesPath = Path.Combine(directoryPath, "types");

			string tdpath = Path.Combine(directoryPath, "typedefs.txt");
			if (File.Exists(tdpath))
				LoadTypedefs(tdpath);

			string enumsPath = Path.Combine(directoryPath, "enums");
			if (Directory.Exists(enumsPath))
			{
				foreach (string path in Directory.GetFiles(enumsPath, "*", SearchOption.AllDirectories))
					LoadEnumType(path);
			}

			foreach (string path in Directory.GetFiles(typesPath, "*", SearchOption.AllDirectories))
			{
				LoadPlaceholderTypes(path);
			}
			List<string> knownNames = knownTypes.Keys.ToList();
			foreach (string name in knownNames)
			{
				if (name != "void" && GetType(name)!.Align < 0)
					DefineType(name);
			}

			foreach (var kvp in knownTypes)
			{
				UserType? utype = kvp.Value as UserType;
				if (utype != null) FinalizeType(utype);
			}
		}

		public FieldType? GetType(string name)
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
				int index = name.LastIndexOf('[');
				if (index == -1) throw new Exception($"Invalid type name {name}");
				string lengthStr = name.Substring(index + 1, name.IndexOf(']', index) - index - 1);
				int length = 0;
				if (lengthStr.Length != 0) length = int.Parse(lengthStr);

				FieldType? baseType = GetType(name.Substring(0, index));
				return baseType != null ? ArrayType.Get(baseType, length) : null;
			}

			if (knownTypes.ContainsKey(name))
				return knownTypes[name];
			else if (typedefs.ContainsKey(name))
				return GetType(typedefs[name]);
			else
				return null;
		}

		public IEnumerable<string> EnumerateTypeNames()
		{
			return knownTypes.Keys.Concat(typedefs.Keys);
		}

		private enum ParsingStatus
		{
			NO_TYPE,
			INHERIT,
			FIELDS
		}

		private Field GetFieldFromLine(string line, string fileName)
		{
			line = line.Trim();
			int? alignAs = null;
			if (line.StartsWith("[align "))
			{
				string alignStr = line.Substring(7, line.IndexOf(']') - 7);
				alignAs = int.Parse(alignStr);
				line = line.Substring(line.IndexOf(']') + 1).TrimStart();
			}

			string[] parts = line.Split(' ');
			if (parts.Length > 2) throw new Exception($"Invalid type definition in {fileName}. Must have 1 or 0 spaces per field. Field: {line}");

			string typeName = parts[0];
			string fieldName = parts.Length > 1 ? parts[1] : "";
			if (fieldName.Contains('{') || fieldName.Contains('}'))
				throw new Exception($"Invalid field name {fieldName}. Cannot contain any of {{}} or spaces.");

			// bit types require special handling
			if (typeName.Contains(":"))
			{
				string[] bfParts = typeName.Split(':');
				FieldType bfBase = GetType(bfParts[0]) ?? throw new Exception($"Invalid bitfield type {typeName} in {fileName}");
				int bitSize = int.Parse(bfParts[1]);

				Primitive_Bits bitType = Primitive_Bits.Get(bitSize, 0, bfBase.Size);
				return new Field() { name = fieldName, offset = 0, type = bitType };
			}
			else
			{
				if (typeName.StartsWith("anonymousType"))
					typeName = $"{fileName}:{typeName}";
				FieldType? type = GetType(typeName);
				if (type != null)
				{
					if (alignAs.HasValue)
						type = new AlignedType(type, alignAs.Value);
					return new Field() { name = fieldName, offset = 0, type = type };
				}
				else
					return new Field() { name = fieldName, offset = 0, type = new ForwardUserType(typeName) };
			}
		}

		private void LoadTypedefs(string path)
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

		private void LoadEnumType(string path)
		{
			string[] fileContents = File.ReadAllLines(path);

			string line = fileContents[0];
			string trimmed = line.Trim();
			string[] parts = trimmed.Split(' ');
			string name = parts[0];
			string baseType = parts[1];

			// baseType should be a primitive, so we should be able to get it
			knownTypes.Add(name, new EnumType(name, GetType(baseType) ?? throw new Exception($"Unexpected enum base type {baseType} in {path}.")));

			// TODO: Make use of the name/value pairs
		}

		private void LoadPlaceholderTypes(string path)
		{
			string[] fileContents = File.ReadAllLines(path);
			string fileName = Path.GetFileName(path);

			ParsingStatus status = ParsingStatus.NO_TYPE;
			bool parsingUnion = false;
			int fieldLinesToRead = -1;
			PlaceholderUserType current = null!;
			foreach (string line in fileContents)
			{
				string trimmed = line.Trim();
				if (status == ParsingStatus.NO_TYPE)
				{
					if (trimmed.Length == 0) continue;

					string[] parts = trimmed.Split(' ');
					int index = 0;
					if (parts[0] == "[union]")
					{
						parsingUnion = true;
						index++;
					}
					if (parts.Length != index + 2) throw new Exception($"Invalid type definition in {path}. Type definition must begin with [[enum] | [union] ]`name` `size`.");
					
					string name = parts[index];
					if (name.StartsWith("anonymousType"))
						name = $"{fileName}:{name}";
					index++;
					int size = Convert.ToInt32(parts[index].Substring(2), 16);

					current = new PlaceholderUserType() { Name = name, Size = size, Union = parsingUnion };
					knownTypes.Add(name, current);

					status = ParsingStatus.INHERIT;
				}
				else if (status == ParsingStatus.INHERIT)
				{
					if (trimmed.StartsWith("fields "))
					{
						status = ParsingStatus.FIELDS;
						string[] parts = trimmed.Split(' ');
						if (parts.Length != 2) throw new Exception($"Invalid type definition in {path}. Must specify number of fields.");
						fieldLinesToRead = int.Parse(parts[1]);
					}
					else if (trimmed.StartsWith("inherits "))
					{
						string[] parts = trimmed.Split(' ');
						for (int i = 1; i < parts.Length; i++)
							current.BaseTypes.Add(parts[i]);
					}
					else
					{
						throw new Exception($"expected inherits or fields in {path}");
					}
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

					current.FieldsByLine.Add(GetFieldFromLine(trimmed, fileName));

					fieldLinesToRead--;
				}
			}

			if (fieldLinesToRead != 0) throw new Exception($"Expected {fieldLinesToRead} more fields in {path}.");
		}

		private void EnsureTypeIsDefined(Field lineField)
		{
			FieldType type = lineField.type;
			if (type is ForwardUserType) type = GetType(type.Name) ?? throw new Exception($"Forward type {type.Name} was not found.");
			if (type.Align < 0)
			{
				DefineType(type.Name);
				type = GetType(type.Name) ?? throw new Exception("Unreachable");
			}
			lineField.type = type;
			if (lineField.type.Align < 0) throw new Exception($"Failed to define type {lineField.type.Name}");
		}

		private List<Field> Lift(FieldType type, uint baseOffset)
		{
			List<Field> ret = new();
			foreach (var kvp in type.Fields)
			{
				Field f = kvp.Value;
				if (f.name == "")
				{
					ret.AddRange(Lift(f.type, baseOffset + f.offset));
				}
				else
				{
					ret.Add(new Field()
					{
						name = f.name,
						offset = f.offset + baseOffset,
						type = f.type
					});
				}
			}

			return ret;
		}

		private UserType DefineType(string name)
		{
			// ensure name refers to a base type
			while (name.EndsWith("]") || name.EndsWith("*"))
			{
				if (name.EndsWith("*")) name = name[..^1];
				if (name.EndsWith("]")) name = name.Substring(0, name.IndexOf('['));
			}

			FieldType type = GetType(name) ?? throw new Exception($"Type {name} cannot be defined because it wasn't parsed.");
			if (type is PlaceholderUserType phtype)
			{
				UserType definedType = new(type.Name, type.Size);

				// vtables and inheritance can be more complicated, but this will do for now
				bool hasVtable = phtype.FieldsByLine.Count > 0 && phtype.FieldsByLine[0].name == "vtable";

				uint offset = 0;
				int bitsOffset = 0;
				bool lastWasBits = false;

				void addField(Field lineField)
				{
					EnsureTypeIsDefined(lineField);

					// alignment
					bool isBitfield = lineField.type is Primitive_Bits;
					if (!lastWasBits || !isBitfield)
					{
						if (bitsOffset > 0) offset++;
						bitsOffset = 0;

						int alignMask = lineField.type.Align - 1;
						while ((offset & alignMask) != 0) offset++;
					}
					if (isBitfield && !lastWasBits)
						bitsOffset = 0;
					lastWasBits = isBitfield;

					// type resolution and field lifting
					Field fieldToAdd;
					if (lineField.type is Primitive_Bits pbField)
					{
						// For now, lets assume tight packing.
						fieldToAdd = new() {
							name = lineField.name,
							offset = offset,
							type = Primitive_Bits.Get(pbField.SizeBits, bitsOffset, pbField.Size)
						};
					}
					else
						fieldToAdd = new() { name = lineField.name, offset = offset, type = lineField.type };

					if (fieldToAdd.name == "")
					{
						List<Field> lifted = Lift(fieldToAdd.type, offset);
						foreach (Field lf in lifted)
							definedType._AddField(lf);
					}
					else
					{
						definedType._AddField(fieldToAdd);
					}

					// size of field
					if (!phtype.Union)
					{
						if (isBitfield)
						{
							bitsOffset += ((Primitive_Bits)lineField.type).SizeBits;
							while (bitsOffset >= 8)
							{
								bitsOffset -= 8;
								offset++;
							}
						}
						else
						{
							offset += (uint)lineField.type.Size;
						}
					}
				}

				if (hasVtable) addField(phtype.FieldsByLine[0]);

				for (int i = 0; i < phtype.BaseTypes.Count; i++)
				{
					string baseTypeName = phtype.BaseTypes[i];
					UserType baseType = DefineType(baseTypeName);
					List<Field> lifted = Lift(baseType, offset);
					foreach (Field lf in lifted)
						definedType._AddField(lf);
					offset += (uint)baseType.Size;
					if (i == phtype.BaseTypes.Count - 1)
						offset -= baseType.endPaddingBytes;
				}

				foreach (Field lineField in phtype.FieldsByLine)
				{
					if (hasVtable && lineField.name == "vtable")
						continue;
					addField(lineField);
				}

				if (definedType.Fields.Count > 0)
				{
					definedType.Align = definedType.Fields.Select(t => t.Value.type.Align).Max();
					// size verification
					if (!phtype.Union)
					{
						if (bitsOffset > 0) offset++;
						int alignMask = definedType.Align - 1;
						while ((offset & alignMask) != 0)
						{
							offset++;
							definedType.endPaddingBytes++;
						}
						if (offset != definedType.Size) throw new Exception($"Incorrect size for {definedType.Name}. Expected {definedType.Size}, got {offset}.");
					}
				}
				else
					definedType.Align = 1;

				// read fields
				foreach (string read in phtype.ReadFields)
				{
					int index = read.IndexOf(':');
					string readName;
					string readFormat;
					if (index == -1)
					{
						readName = "default";
						readFormat = read;
					}
					else
					{
						readName = read.Substring(0, index);
						readFormat = read.Substring(index + 1);
					}

					if (definedType._fields.ContainsKey(readName)) throw new Exception($"Duplicate field name in {name}: {readName}");
					Field f = new() {
						name = readName,
						offset = 0,
						type = new UserTypeReadField(definedType) { format = readFormat, Name = readName }
					};
					if (readName == "default")
						definedType.defaultReadField = f;
					else
						definedType._fields.Add(readName, f);
				}

				knownTypes[type.Name] = definedType;
				return definedType;
			}
			else if (type is UserType utype)
				return utype;
			else
				throw new Exception("Unreachable.");
		}

		private FieldType FinalizeTypeReferencingType(FieldType type)
		{
			if (type is Pointer ptype)
			{
				return Pointer.Get(FinalizeTypeReferencingType(ptype.Pointee));
			}
			else if (type is ArrayType atype)
			{
				return ArrayType.Get(FinalizeTypeReferencingType(atype.BaseType), atype.ArrayLength);
			}
			else if (type is PlaceholderUserType htype)
			{
				return GetType(htype.Name) ?? throw new Exception("Unreachable");
			}
			else
			{
				return type;
			}
		}

		/// <summary>
		/// Ensure that all pointer types point to defined types (if they should).
		/// </summary>
		private void FinalizeType(UserType type)
		{
			foreach (var kvp in type.Fields)
			{
				Field f = kvp.Value;
				f.type = FinalizeTypeReferencingType(f.type);
			}
		}

		/// <summary>
		/// Refers to a type that hasn't begun to be parsed yet. Will not be added to knownTypes.
		/// </summary>
		private class ForwardUserType : FieldType
		{
			public string Name { get; init; }

			public int Size => throw new NotImplementedException();
			public int Align => -1;
			public bool SupportsWrite => false;

			public Dictionary<string, Field> Fields => throw new NotImplementedException();
			public string Read(IMemoryApi memoryApi, uint address) => throw new NotImplementedException();
			public void Write(IMemoryApi memoryApi, uint address, string value) => throw new NotImplementedException();

			public ForwardUserType(string name) { Name = name; }
		}

		/// <summary>
		/// Used during type library parsing.
		/// </summary>
		private class PlaceholderUserType : FieldType
		{
			public required string Name { get; init; }

			/// <summary>
			/// Expected size.
			/// </summary>
			public required int Size { get; init; }

			public int Align => -1;

			public bool SupportsWrite => false;

			public List<string> BaseTypes = new();
			public List<Field> FieldsByLine = new();
			public List<string> ReadFields = new();

			public Dictionary<string, Field> Fields => throw new NotImplementedException();

			public required bool Union { get; init; }

			public string Read(IMemoryApi memoryApi, uint address) => throw new NotImplementedException();
			public void Write(IMemoryApi memoryApi, uint address, string value) => throw new NotImplementedException();
		}
	}
}
