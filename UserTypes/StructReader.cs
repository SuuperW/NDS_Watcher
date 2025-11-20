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

			string fieldName;
			string remainingPath;
			(fieldName, remainingPath) = GetFirstPathPartAndRemaining(path);

			if (type is ArrayType atype)
			{
				if (int.TryParse(fieldName, out int arrIndex))
				{
					if (atype.ArrayLength > 0 && arrIndex >= atype.ArrayLength)
						return $"INVALID ARRAY INDEX {fieldName}, greater than array size {atype.ArrayLength}";
					StructReader reader = new(address + atype.BaseType.Size * arrIndex, atype.BaseType);
					return reader.Read(remainingPath);
				}
				else
					return "INVALID ARRAY INDEX " + fieldName;
			}
			else if (type is Pointer ptype)
			{
				int arrIndex = 0;
				bool isIndexing = int.TryParse(fieldName, out arrIndex);
				int pointedAddress = ptype.ReadPointedAddress(memory, address);
				if (pointedAddress == 0) return "NULL POINTER";
				StructReader reader = new(pointedAddress + ptype.Pointee.Size * arrIndex, ptype.Pointee);
				if (isIndexing)
					return reader.Read(remainingPath);
				else
					return reader.Read(path);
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

		public (FieldType type, string nextPathSegment) GetLastValidType(string path)
		{
			if (path == "")
				return (type, "");

			string fieldName;
			string remainingPath;
			(fieldName, remainingPath) = GetFirstPathPartAndRemaining(path);

			if (type is ArrayType atype)
			{
				if (int.TryParse(fieldName, out int arrIndex))
				{
					if (atype.ArrayLength > 0 && arrIndex >= atype.ArrayLength)
						return (type, fieldName);
					StructReader reader = new(address + atype.BaseType.Size * arrIndex, atype.BaseType);
					return reader.GetLastValidType(remainingPath);
				}
				else
					return (type, fieldName);
			}
			else if (type is Pointer ptype)
			{
				int arrIndex = 0;
				bool isIndexing = int.TryParse(fieldName, out arrIndex);
				int pointedAddress = ptype.ReadPointedAddress(memory, address);
				StructReader reader = new(pointedAddress + ptype.Pointee.Size * arrIndex, ptype.Pointee);
				if (isIndexing)
					return reader.GetLastValidType(remainingPath);
				else
					return reader.GetLastValidType(path);
			}

			if (type.Fields.TryGetValue(fieldName, out Field firstField))
			{
				StructReader reader = new(address + firstField.offset, firstField.type);
				return reader.GetLastValidType(remainingPath);
			}
			else
			{
				return (type, fieldName);
			}
		}

		public static (string, string) GetFirstPathPartAndRemaining(string path)
		{
			int index = path.IndexOf('.');
			string firstPart;
			string remainingPath;
			if (index == -1)
			{
				firstPart = path;
				remainingPath = "";
			}
			else
			{
				firstPart = path.Substring(0, index);
				remainingPath = path.Substring(index + 1);
			}

			return (firstPart, remainingPath);
		}

		internal StructReader(int address, FieldType type)
		{
			this.address = address;
			this.type = type;
		}
	}
}
