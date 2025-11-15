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

		private Dictionary<string, Field> _fields = new() {
			{ "hex", new Field() { name = "hex", offset = 0, type = Primitive_u32.Hex.Instance } },
		};
		public Dictionary<string, Field> Fields => [ ];


		private static Func<IMemoryApi, int, string> read = (m, a) => m.ReadU32(a, ARM9.Bus).ToString();
		public Func<IMemoryApi, int, string> Read => read;

		public EnumType(string name)
		{
			Name = name;
		}
	}
}
