using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;

namespace NDS_Watcher
{
	internal class ExpHeapAllocationHeader : FieldType
	{
		public string Name => "ExpHeapAllocationHeader";

		public int Size => 16;

		public int Align => 4;

		private Dictionary<string, Field> _fields = new()
		{
			{ "signature", new() { name = "signature", offset = 0, type = Primitive_u16.Instance } },
			{ "attribute", new() { name = "attribute", offset = 2, type = Primitive_u16.Instance } },
			{ "size", new() { name = "size", offset = 4, type = Primitive_u32.Instance } },
			{ "previous", new() { name = "previous", offset = 8, type = Pointer.Get(Instance) } },
			{ "next", new() { name = "next", offset = 12, type = Pointer.Get(Instance) } },
		};
		public Dictionary<string, Field> Fields => _fields;

		public bool SupportsWrite => false;

		public static ExpHeapAllocationHeader Instance = new();

		public string Read(IMemoryApi memoryApi, uint address)
		{
			return $"ExpHeapAllocationHeader at {address:X8}, size {memoryApi.ReadU32(address + 4)}";
		}

		public void Write(IMemoryApi memoryApi, uint address, string value)
		{
			throw new NotSupportedException();
		}
	}
}
