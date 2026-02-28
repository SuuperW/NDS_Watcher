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
	public class ReadInfo
	{
		public FieldType type;
		public uint address;
		public string? error;

		private IMemoryApi? _memoryApi;

		public ReadInfo(FieldType type, uint address, IMemoryApi memory)
		{
			this.address = address;
			this.type = type;
			_memoryApi = memory;
		}

		public ReadInfo(string error)
		{
			this.error = error;
			this.type = Primitive_Void.Instance;
		}

		public string Read() => error ?? type.Read(_memoryApi!, address);
	}

	internal static class StructReader
	{
		public static ReadInfo Get(string path, IMemoryApi memoryApi, uint address, FieldType type)
		{
			if (path == "")
			{
				return new(type, address, memoryApi);
			}

			string fieldName;
			string remainingPath;
			(fieldName, remainingPath) = GetFirstPathPartAndRemaining(path);

			if (type is ArrayType atype)
			{
				if (uint.TryParse(fieldName, out uint arrIndex))
				{
					if (atype.ArrayLength > 0 && arrIndex >= atype.ArrayLength)
						return new($"INVALID ARRAY INDEX {fieldName}, greater than array size {atype.ArrayLength}");
					return Get(remainingPath, memoryApi, address + (uint)atype.BaseType.Size * arrIndex, atype.BaseType);
				}
				else
					return new("INVALID ARRAY INDEX " + fieldName);
			}
			else if (type is Pointer ptype)
			{
				uint arrIndex = 0;
				bool isIndexing = uint.TryParse(fieldName, out arrIndex);
				uint pointedAddress = ptype.ReadPointedAddress(memoryApi, address);
				if (pointedAddress == 0) return new("NULL POINTER");
				if (isIndexing)
					return Get(remainingPath, memoryApi, pointedAddress + (uint)ptype.Pointee.Size * arrIndex, ptype.Pointee);
				else
					return Get(path, memoryApi, pointedAddress + (uint)ptype.Pointee.Size * arrIndex, ptype.Pointee);
			}

			if (type.Fields.TryGetValue(fieldName, out Field firstField))
			{
				return Get(remainingPath, memoryApi, address + firstField.offset, firstField.type);
			}
			else
			{
				return new("INVALID FIELD NAME " + fieldName);
			}
		}

		public static ReadInfo Get(string path, IMemoryApi memoryApi, SymbolSet symbols)
		{
			(string symbolName, string readPath) = GetFirstPathPartAndRemaining(path);
			Field? gfield = symbols.Get(symbolName);
			if (gfield == null)
				return new($"Unknown symbol {symbolName}");
			else
				return Get(readPath, memoryApi, gfield.offset, gfield.type);
		}

		public static (FieldType type, string nextPathSegment) GetLastValidType(string path, FieldType baseType)
		{
			if (path == "")
				return (baseType, "");

			string fieldName;
			string remainingPath;
			(fieldName, remainingPath) = GetFirstPathPartAndRemaining(path);

			if (baseType is ArrayType atype)
			{
				if (int.TryParse(fieldName, out int arrIndex))
				{
					if (atype.ArrayLength > 0 && arrIndex >= atype.ArrayLength)
						return (baseType, path);
					return GetLastValidType(remainingPath, atype.BaseType);
				}
				else
					return (baseType, path);
			}
			else if (baseType is Pointer ptype)
			{
				bool isIndexing = int.TryParse(fieldName, out _);
				if (isIndexing)
					return GetLastValidType(remainingPath, ptype.Pointee);
				else
					return GetLastValidType(path, ptype.Pointee);
			}

			if (baseType.Fields.TryGetValue(fieldName, out Field firstField))
			{
				return GetLastValidType(remainingPath, firstField.type);
			}
			else
			{
				return (baseType, path);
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
	}
}
