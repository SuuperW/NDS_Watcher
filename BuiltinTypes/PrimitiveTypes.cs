using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Text;
using System.Linq;
using System.Management.Instrumentation;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;

namespace NDS_Watcher
{
	internal class Primitive_s64 : FieldType
	{
		public string Name => "s64";

		public int Size => 8;
		public int Align => Size;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		private static Func<IMemoryApi, int, string> read = (m, a) => {
			var apiBytes = m.ReadByteRange(a, 8, ARM9.Bus);
			byte[] b = apiBytes as byte[] ?? apiBytes.ToArray();
			return BitConverter.ToInt64(b, 0).ToString();
		};
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_s64() { }

		public static Primitive_s64 Instance = new();
	}

	internal class Primitive_u64 : FieldType
	{
		public string Name => "u64";

		public int Size => 8;
		public int Align => Size;

		private Dictionary<string, Field> _fields = new() {
			{ "hex", new Field() { name = "hex", offset = 0, type = Hex.Instance } },
		};
		public Dictionary<string, Field> Fields => [ ];

		private static Func<IMemoryApi, int, string> read = (m, a) => {
			var apiBytes = m.ReadByteRange(a, 8, ARM9.Bus);
			byte[] b = apiBytes as byte[] ?? apiBytes.ToArray();
			return BitConverter.ToUInt64(b, 0).ToString();
		};
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_u64() { }

		public static Primitive_u64 Instance = new();

		class Hex : FieldType
		{
			public string Name => "hex";

			public int Size => 8;
			public int Align => Size;

			private Dictionary<string, Field> _fields = [ ];
			public Dictionary<string, Field> Fields => _fields;

			private static Func<IMemoryApi, int, string> read = (m, a) => {
				var apiBytes = m.ReadByteRange(a, 8, ARM9.Bus);
				byte[] b = apiBytes as byte[] ?? apiBytes.ToArray();
				return BitConverter.ToInt64(b, 0).ToString("X16");
			};
			public Func<IMemoryApi, int, string> Read => read;

			private Hex() { }

			public static Hex Instance = new();
		}
	}

	internal class Primitive_s32 : FieldType
	{
		public string Name => "s32";

		public int Size => 4;
		public int Align => Size;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadS32(a, ARM9.Bus).ToString();
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_s32() { }

		public static Primitive_s32 Instance = new();
	}

	internal class Primitive_u32 : FieldType
	{
		public string Name => "u32";

		public int Size => 4;
		public int Align => Size;

		private Dictionary<string, Field> _fields = new() {
			{ "hex", new Field() { name = "hex", offset = 0, type = Hex.Instance } },
		};
		public Dictionary<string, Field> Fields => [ ];

		private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadU32(a, ARM9.Bus).ToString();
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_u32() { }

		public static Primitive_u32 Instance = new();

		internal class Hex : FieldType
		{
			public string Name => "hex";

			public int Size => 4;
			public int Align => Size;

			private Dictionary<string, Field> _fields = [ ];
			public Dictionary<string, Field> Fields => _fields;

			private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadU32(a, ARM9.Bus).ToString("X8");
			public Func<IMemoryApi, int, string> Read => read;

			private Hex() { }

			public static Hex Instance = new();
		}
	}

	internal class Primitive_s16 : FieldType
	{
		public string Name => "s16";

		public int Size => 2;
		public int Align => Size;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadS16(a, ARM9.Bus).ToString();
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_s16() { }

		public static Primitive_s16 Instance = new();
	}

	internal class Primitive_u16 : FieldType
	{
		public string Name => "u16";

		public int Size => 2;
		public int Align => Size;

		private Dictionary<string, Field> _fields = new() {
			{ "hex", new Field() { name = "hex", offset = 0, type = Hex.Instance } },
		};
		public Dictionary<string, Field> Fields => [ ];

		private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadU16(a, ARM9.Bus).ToString();
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_u16() { }

		public static Primitive_u16 Instance = new();

		class Hex : FieldType
		{
			public string Name => "hex";

			public int Size => 2;
			public int Align => Size;

			private Dictionary<string, Field> _fields = [ ];
			public Dictionary<string, Field> Fields => _fields;

			private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadU16(a, ARM9.Bus).ToString("X4");
			public Func<IMemoryApi, int, string> Read => read;

			private Hex() { }

			public static Hex Instance = new();
		}
	}

	internal class Primitive_s8 : FieldType
	{
		public string Name => "s8";

		public int Size => 1;
		public int Align => Size;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadS8(a, ARM9.Bus).ToString();
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_s8() { }

		public static Primitive_s8 Instance = new();
	}

	internal class Primitive_u8 : FieldType
	{
		public string Name => "u8";

		public int Size => 1;
		public int Align => Size;

		private Dictionary<string, Field> _fields = new() {
			{ "hex", new Field() { name = "hex", offset = 0, type = Hex.Instance } },
		};
		public Dictionary<string, Field> Fields => [ ];

		private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadU8(a, ARM9.Bus).ToString();
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_u8() { }

		public static Primitive_u8 Instance = new();

		class Hex : FieldType
		{
			public string Name => "hex";

			public int Size => 1;
			public int Align => Size;

			private Dictionary<string, Field> _fields = [ ];
			public Dictionary<string, Field> Fields => _fields;

			private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadU8(a, ARM9.Bus).ToString("X2");
			public Func<IMemoryApi, int, string> Read => read;

			private Hex() { }

			public static Hex Instance = new();
		}
	}

	internal class Primitive_fx32 : FieldType
	{
		public string Name => "fx32";

		public int Size => 4;
		public int Align => Size;

		private Dictionary<string, Field> _fields = new() {
			{ "int", new Field() { name = "int", offset = 0, type = Primitive_s32.Instance } },
		};
		public Dictionary<string, Field> Fields => _fields;

		private static Func<IMemoryApi, int, string> read = (m, a) => (m.ReadS32(a, ARM9.Bus) / 4096d).ToString();
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_fx32() { }

		public static Primitive_fx32 Instance = new();
	}

	internal class Primitive_fx16 : FieldType
	{
		public string Name => "fx16";

		public int Size => 2;
		public int Align => Size;

		private Dictionary<string, Field> _fields = new() {
			{ "int", new Field() { name = "int", offset = 0, type = Primitive_s16.Instance } },
		};
		public Dictionary<string, Field> Fields => _fields;

		private static Func<IMemoryApi, int, string> read = (m, a) => (m.ReadS16(a, ARM9.Bus) / 4096d).ToString();
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_fx16() { }

		public static Primitive_fx16 Instance = new();
	}

	internal class Primitive_Bits : FieldType
	{
		public string Name => "bits_" + SizeBits;

		private readonly int _bitOffset;
		private readonly int _size;
		public int SizeBits;
		public int Size => _size;
		public int Align => _size;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;
	
		private string read(IMemoryApi m, int a)
		{
			var apiThing = m.ReadByteRange(a, _size, ARM9.Bus);
			byte[] b = apiThing as byte[] ?? apiThing.ToArray();
			byte[] padded = new byte[8];
			Array.Copy(b, padded, b.Length);
			ulong baseValue = BitConverter.ToUInt64(padded, 0);
			ulong value = (baseValue >> _bitOffset) << (64 - SizeBits) >> (64 - SizeBits);
			return value.ToString();
		}
		public Func<IMemoryApi, int, string> Read => read;

		private Primitive_Bits(int bitCount, int bitOffset, int baseTypeByteSize)
		{
			if (bitOffset + bitCount > 64 || bitCount < 1 || bitOffset < 0 || baseTypeByteSize < 1)
				throw new Exception("Invalid bits field.");

			_size = baseTypeByteSize;
			SizeBits = bitCount;
			_bitOffset = bitOffset;
		}

		private static Dictionary<int, Primitive_Bits> _instances = new();
		public static Primitive_Bits Get(int bitCount, int bitOffset, int baseTypeByteSize)
		{
			if (_instances.TryGetValue(bitCount | (bitOffset << 8) | (baseTypeByteSize << 16), out Primitive_Bits ret))
			{
				return ret;
			}
			return _instances[bitCount | (bitOffset << 8)] = new(bitCount, bitOffset, baseTypeByteSize);
		}
	}

	internal class Primitive_Void : FieldType
	{
		public string Name => "void";

		public int Size => throw new Exception("attempted to access void");

		public int Align => throw new Exception("attempted to access void");

		public Dictionary<string, Field> Fields => throw new Exception("attempted to access void");

		public Func<IMemoryApi, int, string> Read => throw new Exception("attempted to access void");

		private Primitive_Void() { }

		public static Primitive_Void Instance = new();
	}
}
