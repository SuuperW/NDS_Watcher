using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;

namespace NDS_Watcher
{
	internal class Pointer : FieldType
	{
		public FieldType Pointee;

		public string Name => $"{Pointee}*";

		public int Size => 4;
		public int Align => Size;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadU32(a, ARM9.Bus).ToString("X8");
		public Func<IMemoryApi, int, string> Read => read;

		private Pointer(FieldType pointee)
		{
			Pointee = pointee;
		}

		public int ReadPointedAddress(IMemoryApi m, int a)
		{
			return m.ReadS32(a, ARM9.Bus);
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

			private Dictionary<string, Field> _fields = [ ];
			public Dictionary<string, Field> Fields => _fields;

			private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadU32(a, ARM9.Bus).ToString("X8");
			public Func<IMemoryApi, int, string> Read => read;

			private VoidPointer() { }

			public static VoidPointer Instance = new();
		}
	}
}
