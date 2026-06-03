using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;

namespace NDS_Watcher.BuiltinTypes
{
	internal class AlignedType : FieldType
	{
		private FieldType _base;

		public string Name => _base.Name;

		public int Size => _base.Size;

		public int Align { get; private set; }

		public Dictionary<string, Field> Fields => _base.Fields;

		public bool SupportsWrite => _base.SupportsWrite;

		public string Read(IMemoryApi memoryApi, uint address) => _base.Read(memoryApi, address);

		public void Write(IMemoryApi memoryApi, uint address, string value) => _base.Write(memoryApi, address, value);

		public AlignedType(FieldType baseType, int alignSize)
		{
			_base = baseType;
			Align = alignSize;
		}
	}
}
