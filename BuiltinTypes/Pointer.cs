using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;

namespace NDS_Watcher
{
	internal class Pointer : FieldType
	{
		public FieldType Pointee;

		public string Name => $"{Pointee.Name}*";

		public int Size => 4;
		public int Align => Size;
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadU32(address, ARM9.Bus).ToString("X8");
		public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteU32(address, uint.Parse(value, NumberStyles.HexNumber), ARM9.Bus);

		private Pointer(FieldType pointee)
		{
			Pointee = pointee;
		}

		public uint ReadPointedAddress(IMemoryApi m, uint a)
		{
			return m.ReadU32(a, ARM9.Bus);
		}

		private static Dictionary<FieldType, Pointer> instances = new();
		public static Pointer Get(FieldType pointee)
		{
			if (instances.ContainsKey(pointee))
				return instances[pointee];

			return instances[pointee] = new(pointee);
		}

		static Pointer()
		{
			instances.Add(Primitive_Void.Instance, new(Primitive_u32.Instance));
		}

		public static FieldType Void => VoidPointer.Instance;

		private class VoidPointer : FieldType
		{
			public string Name => "void*";

			public int Size => 4;
			public int Align => Size;
			public bool SupportsWrite => true;

			private Dictionary<string, Field> _fields = [ ];
			public Dictionary<string, Field> Fields => _fields;

			public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadU32(address, ARM9.Bus).ToString("X8");
			public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteU32(address, uint.Parse(value, NumberStyles.HexNumber), ARM9.Bus);

			private VoidPointer() { }

			public static VoidPointer Instance = new();
		}
	}
}
