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

		internal Dictionary<string, Field> _fields;
		public Dictionary<string, Field> Fields => _fields;

		internal Field? defaultReadField;
		public Func<IMemoryApi, int, string> Read => (m, a) => defaultReadField?.type.Read(m, a) ?? $"{Name} at {a:X8}";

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
