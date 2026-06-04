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
		private FieldType _baseType;

		public string Name { get; private set; }

		public int Size => _baseType.Size;

		public int Align => _baseType.Align;

		public bool SupportsWrite => true;

		public Dictionary<string, Field> Fields => _baseType.Fields;


		public string Read(IMemoryApi memoryApi, uint address) => _baseType.Read(memoryApi, address);
		public void Write(IMemoryApi memoryApi, uint address, string value) => _baseType.Write(memoryApi, address, value);

		public EnumType(string name, FieldType baseType)
		{
			Name = name;
			_baseType = baseType;
		}
	}
}
