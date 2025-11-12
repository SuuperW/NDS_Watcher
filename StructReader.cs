using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using BizHawk.Client.Common;
using BizHawk.Emulation.Common;

namespace NDS_Watcher
{
	internal class StructReader
	{
		// definition
		private FieldType type;

		// location
		public int address;

		// methods to read
		public static IMemoryApi memory = null!; // SET ME IN TOOL CONSTRUCTOR!
		public string Read(string path)
		{
			if (path == "")
			{
				return type.Read(memory, address);
			}

			if (type is Pointer ptype)
			{
				StructReader reader = new(ptype.ReadPointedAddress(memory, address), ptype.Pointee);
				if (path == "*")
					return reader.Read("");
				else
					return reader.Read(path);
			}

			int index = path.IndexOf('.');
			string fieldName;
			string remainingPath;
			if (index == -1)
			{
				fieldName = path;
				remainingPath = "";
			}
			else
			{
				fieldName = path.Substring(0, index);
				remainingPath = path.Substring(index + 1);
			}

			if (type is ArrayType atype)
			{
				if (int.TryParse(fieldName, out int arrIndex))
				{
					if (atype.ArrayLength != -1 && arrIndex >= atype.ArrayLength)
						return $"INVALID ARRAY INDEX {fieldName}, greater than array size {atype.ArrayLength}";
					StructReader reader = new(atype.ReadPointedAddress(memory, address + atype.BaseType.Size * arrIndex), atype.BaseType);
					return reader.Read(remainingPath);
				}
				else
					return "INVALID ARRAY INDEX " + fieldName;
			}

			if (type.Fields.TryGetValue(fieldName, out Field firstField))
			{
				StructReader reader = new(address + firstField.offset, firstField.type);
				return reader.Read(remainingPath);
			}
			else
			{
				return "INVALID FIELD NAME " + fieldName;
			}
		}

		internal StructReader(int address, FieldType type)
		{
			this.address = address;
			this.type = type;
		}
	}
}
