using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BizHawk.Client.Common;

namespace NDS_Watcher
{
	public interface FieldType
	{
		string Name { get; }
		int Size { get; }
		int Align { get; }

		Dictionary<string, Field> Fields { get; }

		string Read(IMemoryApi memoryApi, uint address);
		void Write(IMemoryApi memoryApi, uint address, string value);

		bool SupportsWrite { get; }
	}

	public class Field
	{
		public required uint offset;
		public string name = "";
		
		public required FieldType type;

		public static bool IsPointerOrArray(FieldType type)
		{
			return type is Pointer;
		}

		public void Save(BinaryWriter stream)
		{
			stream.Write(offset);
			stream.Write(name);
			stream.Write(type.Name);
		}

		public static Field Load(BinaryReader stream, ITypeLibrary library)
		{
			uint offset = stream.ReadUInt32();
			string name = stream.ReadString();
			string typeName = stream.ReadString();
			FieldType? type = library.GetType(typeName);
			if (type == null) throw new InvalidDataException($"Type {typeName} doesn't exist.");

			return new()
			{
				name = name,
				offset = offset,
				type = type,
			};
		}
	}

}
