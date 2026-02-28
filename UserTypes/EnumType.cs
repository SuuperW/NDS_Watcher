using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;

namespace NDS_Watcher
{
	internal class EnumType : FieldType
	{
		public string Name { get; private set; }

		public int Size => 4;

		public int Align => 4;

		public bool SupportsWrite => true;

		private Dictionary<string, Field> _fields = new() {
			{ "hex", new Field() { name = "hex", offset = 0, type = Primitive_u32.Hex.Instance } },
		};
		public Dictionary<string, Field> Fields => _fields;


		public string Read(IMemoryApi memoryApi, uint address) => memoryApi.ReadU32(address, ARM9.Bus).ToString();
		public void Write(IMemoryApi memoryApi, uint address, string value) => memoryApi.WriteU32(address, uint.Parse(value), ARM9.Bus);

		public EnumType(string name)
		{
			Name = name;
		}
	}
}
