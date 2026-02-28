using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using System.Management.Instrumentation;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;

namespace NDS_Watcher
{
	//internal abstract class Primitive_Integer : FieldType
	//{
	//	public abstract string Name { get; }
	//	public abstract int Size { get; }
	//	public abstract int Align { get; }
	//	public abstract Dictionary<string, Field> Fields { get; }
	//	public abstract bool SupportsWrite { get; }

	//	public abstract string Read(IMemoryApi memoryApi, uint address);

	//	public long ReadAsInt(IMemoryApi memoryApi, uint address)
	//	{
	//		var apiBytes = memoryApi.ReadByteRange(address, Size, ARM9.Bus);
	//		byte[] b = apiBytes as byte[] ?? apiBytes.ToArray();
	//		byte[] padded = new byte[8];
	//		Array.Copy(b, padded, b.Length);
	//		return BitConverter.ToInt64(padded, 0);
	//	}

	//	public abstract void Write(IMemoryApi memoryApi, uint address, string value);
	//}

	internal class Primitive_s64 : FieldType
	{
		public string Name => "s64";

		public int Size => 8;
		public int Align => 4;
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address)
		{
			var apiBytes = memoryApi.ReadByteRange(address, 8, ARM9.Bus);
			byte[] b = apiBytes as byte[] ?? apiBytes.ToArray();
			return BitConverter.ToInt64(b, 0).ToString();
		}
		public void Write(IMemoryApi memoryApi, uint address, string value)
		{
			byte[] b = BitConverter.GetBytes(ulong.Parse(value));
			memoryApi.WriteByteRange(address, b, ARM9.Bus);
		}

		private Primitive_s64() { }

		public static Primitive_s64 Instance = new();
	}

	internal class Primitive_u64 : FieldType
	{
		public string Name => "u64";

		public int Size => 8;
		public int Align => 4;
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = new() {
			{ "hex", new Field() { name = "hex", offset = 0, type = Hex.Instance } },
		};
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address)
		{
			var apiBytes = memoryApi.ReadByteRange(address, 8, ARM9.Bus);
			byte[] b = apiBytes as byte[] ?? apiBytes.ToArray();
			return BitConverter.ToUInt64(b, 0).ToString();
		}
		public void Write(IMemoryApi memoryApi, uint address, string value)
		{
			byte[] b = BitConverter.GetBytes(long.Parse(value));
			memoryApi.WriteByteRange(address, b, ARM9.Bus);
		}

		private Primitive_u64() { }

		public static Primitive_u64 Instance = new();

		class Hex : FieldType
		{
			public string Name => "hex";

			public int Size => 8;
			public int Align => 4;
			public bool SupportsWrite => true;

			private Dictionary<string, Field> _fields = [ ];
			public Dictionary<string, Field> Fields => _fields;

			public string Read(IMemoryApi memoryApi, uint address)
			{
				var apiBytes = memoryApi.ReadByteRange(address, 8, ARM9.Bus);
				byte[] b = apiBytes as byte[] ?? apiBytes.ToArray();
				return BitConverter.ToInt64(b, 0).ToString("X16");
			}
			public void Write(IMemoryApi memoryApi, uint address, string value)
			{
				byte[] b = BitConverter.GetBytes(ulong.Parse(value, NumberStyles.HexNumber));
				memoryApi.WriteByteRange(address, b, ARM9.Bus);
			}

			private Hex() { }

			public static Hex Instance = new();
		}
	}

	internal class Primitive_s32 : FieldType
	{
		public string Name => "s32";

		public int Size => 4;
		public int Align => Size;
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadS32(address, ARM9.Bus).ToString();
		public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteS32(address, int.Parse(value), ARM9.Bus);

		private Primitive_s32() { }

		public static Primitive_s32 Instance = new();
	}

	internal class Primitive_u32 : FieldType
	{
		public string Name => "u32";

		public int Size => 4;
		public int Align => Size;
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = new() {
			{ "hex", new Field() { name = "hex", offset = 0, type = Hex.Instance } },
		};
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadU32(address, ARM9.Bus).ToString();
		public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteU32(address, uint.Parse(value), ARM9.Bus);

		private Primitive_u32() { }

		public static Primitive_u32 Instance = new();

		internal class Hex : FieldType
		{
			public string Name => "hex";

			public int Size => 4;
			public int Align => Size;
			public bool SupportsWrite => true;

			private Dictionary<string, Field> _fields = [ ];
			public Dictionary<string, Field> Fields => _fields;

			public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadU32(address, ARM9.Bus).ToString("X8");
			public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteU32(address, uint.Parse(value, NumberStyles.HexNumber), ARM9.Bus);

			private Hex() { }

			public static Hex Instance = new();
		}
	}

	internal class Primitive_s16 : FieldType
	{
		public string Name => "s16";

		public int Size => 2;
		public int Align => Size;

		public bool SupportsWrite => true;
		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadS16(address, ARM9.Bus).ToString();
		public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteS16(address, short.Parse(value), ARM9.Bus);

		private Primitive_s16() { }

		public static Primitive_s16 Instance = new();
	}

	internal class Primitive_u16 : FieldType
	{
		public string Name => "u16";

		public int Size => 2;
		public int Align => Size;
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = new() {
			{ "hex", new Field() { name = "hex", offset = 0, type = Hex.Instance } },
		};
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadU16(address, ARM9.Bus).ToString();
		public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteU16(address, ushort.Parse(value), ARM9.Bus);

		private Primitive_u16() { }

		public static Primitive_u16 Instance = new();

		class Hex : FieldType
		{
			public string Name => "hex";

			public int Size => 2;
			public int Align => Size;
			public bool SupportsWrite => true;

			private Dictionary<string, Field> _fields = [ ];
			public Dictionary<string, Field> Fields => _fields;

			public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadU16(address, ARM9.Bus).ToString("X4");
			public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteU16(address, ushort.Parse(value, NumberStyles.HexNumber), ARM9.Bus);

			private Hex() { }

			public static Hex Instance = new();
		}
	}

	internal class Primitive_s8 : FieldType
	{
		public string Name => "s8";

		public int Size => 1;
		public int Align => Size;
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadS8(address, ARM9.Bus).ToString();
		public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteS8(address, sbyte.Parse(value), ARM9.Bus);

		private Primitive_s8() { }

		public static Primitive_s8 Instance = new();
	}

	internal class Primitive_u8 : FieldType
	{
		public string Name => "u8";

		public int Size => 1;
		public int Align => Size;
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = new() {
			{ "hex", new Field() { name = "hex", offset = 0, type = Hex.Instance } },
		};
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadU8(address, ARM9.Bus).ToString();
		public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteU8(address, byte.Parse(value), ARM9.Bus);

		private Primitive_u8() { }

		public static Primitive_u8 Instance = new();

		class Hex : FieldType
		{
			public string Name => "hex";

			public int Size => 1;
			public int Align => Size;
			public bool SupportsWrite => true;

			private Dictionary<string, Field> _fields = [ ];
			public Dictionary<string, Field> Fields => _fields;

			public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadU8(address, ARM9.Bus).ToString("X2");
			public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteU8(address, byte.Parse(value, NumberStyles.HexNumber), ARM9.Bus);

			private Hex() { }

			public static Hex Instance = new();
		}
	}

	internal class Primitive_fx32 : FieldType
	{
		public string Name => "fx32";

		public int Size => 4;
		public int Align => Size;
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = new() {
			{ "int", new Field() { name = "int", offset = 0, type = Primitive_s32.Instance } },
		};
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address) => (memoryApi.ReadS32(address, ARM9.Bus) / 4096d).ToString("f4");
		public void Write(IMemoryApi memoryApi, uint address, string value)
		{
			double dv = double.Parse(value);
			int iv = (int)Math.Round(dv * 4096);
			memoryApi.WriteS32(address, iv, ARM9.Bus);
		}

		private Primitive_fx32() { }

		public static Primitive_fx32 Instance = new();
	}

	internal class Primitive_fx16 : FieldType
	{
		public string Name => "fx16";

		public int Size => 2;
		public int Align => Size;
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = new() {
			{ "int", new Field() { name = "int", offset = 0, type = Primitive_s16.Instance } },
		};
		public Dictionary<string, Field> Fields => _fields;

		public string Read(IMemoryApi memoryApi, uint address) => (memoryApi.ReadS16(address, ARM9.Bus) / 4096d).ToString("f4");
		public void Write(IMemoryApi memoryApi, uint address, string value)
		{
			double dv = double.Parse(value);
			short iv = (short)Math.Round(dv * 4096);
			memoryApi.WriteS16(address, iv, ARM9.Bus);
		}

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
		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = [ ];
		public Dictionary<string, Field> Fields => _fields;
	
		public string Read(IMemoryApi memoryApi, uint address)
		{
			var apiThing = memoryApi.ReadByteRange(address, _size, ARM9.Bus);
			byte[] b = apiThing as byte[] ?? apiThing.ToArray();
			byte[] padded = new byte[8];
			Array.Copy(b, padded, b.Length);
			ulong baseValue = BitConverter.ToUInt64(padded, 0);
			ulong value = (baseValue >> _bitOffset) << (64 - SizeBits) >> (64 - SizeBits);
			return value.ToString();
		}
		public void Write(IMemoryApi memoryApi, uint address, string value)
		{
			ulong parsedValue = ulong.Parse(value);
			ulong shiftedValue = parsedValue << _bitOffset;
			byte[] bytesValue = BitConverter.GetBytes(shiftedValue);

			var apiThing = memoryApi.ReadByteRange(address, _size, ARM9.Bus);
			byte[] b = apiThing as byte[] ?? apiThing.ToArray();

			ulong mask = 1;
			for (int i = 1; i < SizeBits; i++)
				mask = mask | (1ul << i);
			byte[] byteMask = BitConverter.GetBytes(mask);

			for (int i = 0; i < b.Length; i++)
			{
				memoryApi.WriteByte(address + i, (uint)((b[i] & ~byteMask[i]) | bytesValue[i]), ARM9.Bus);
			}
		}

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
		public bool SupportsWrite => false;

		public Dictionary<string, Field> Fields => throw new Exception("attempted to access void");

		public string Read(IMemoryApi memoryApi, uint address) => throw new Exception("attempted to access void");
		public void Write(IMemoryApi memoryApi, uint address, string value) => throw new Exception("attempted to access void");

		private Primitive_Void() { }

		public static Primitive_Void Instance = new();
	}
}
