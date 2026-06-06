using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;

namespace NDS_Watcher
{
	internal class UserType : FieldType
	{
		public string Name { get; private set; }

		public int Size { get; private set; }

		public int Align { get; internal set; } = -1; // Set me during parse.

		public bool SupportsWrite => false;

		internal Dictionary<string, Field> _fields;
		public Dictionary<string, Field> Fields => _fields;

		internal Field? defaultReadField;
		public string Read(IMemoryApi memoryApi, uint address) => defaultReadField?.type.Read(memoryApi, address) ?? $"{Name} at {address:X8}";
		public void Write(IMemoryApi memoryApi, uint address, string value) => throw new NotSupportedException();

		public uint endPaddingBytes = 0;

		internal UserType(string name, int size)
		{
			Name = name;
			Size = size;

			_fields = new();
		}

		internal void _AddField(Field f)
		{
			if (f.name == "_") return;

			if (_fields.ContainsKey(f.name))
				throw new Exception($"Duplicate field name {f.name} in type {Name}");
			_fields.Add(f.name, f);
		}
	}
}
