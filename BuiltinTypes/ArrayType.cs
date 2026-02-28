using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;

namespace NDS_Watcher
{
	internal class ArrayType : FieldType
	{
		public FieldType BaseType;
		public int ArrayLength;

		public string Name => ArrayLength == -1 ? $"{BaseType.Name}[]" : $"{BaseType.Name}[{ArrayLength}]";

		public int Size => ArrayLength == -1 ? 0 : BaseType.Size * ArrayLength;
		public int Align => BaseType.Align;

		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address) => $"array of {ArrayLength} {BaseType.Name} at {address:X8}";
		public void Write(IMemoryApi memoryApi, uint address, string value) => throw new NotImplementedException();

		private ArrayType(FieldType baseType, int size)
		{
			BaseType = baseType;
			this.ArrayLength = size;
		}

		public int ReadPointedAddress(IMemoryApi m, uint a)
		{
			return m.ReadS32(a, ARM9.Bus);
		}

		private static Dictionary<int, Dictionary<FieldType, ArrayType>> instances = new();
		public static ArrayType Get(FieldType baseType, int size)
		{
			if (instances.ContainsKey(size) && instances[size].ContainsKey(baseType))
				return instances[size][baseType];

			if (!instances.ContainsKey(size))
				instances[size] = new();
			return instances[size][baseType] = new(baseType, size);
		}
	}
}
