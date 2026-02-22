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
	internal static class StructReader
	{
		public static string Read(string path, IMemoryApi memoryApi, int address, FieldType type)
		{
			if (path == "")
			{
				return type.Read(memoryApi, address);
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
					return Read(remainingPath, memoryApi, address + atype.BaseType.Size * arrIndex, atype.BaseType);
				}
				else
					return "INVALID ARRAY INDEX " + fieldName;
			}
			else if (type is Pointer ptype)
			{
				int arrIndex = 0;
				bool isIndexing = int.TryParse(fieldName, out arrIndex);
				int pointedAddress = ptype.ReadPointedAddress(memoryApi, address);
				if (pointedAddress == 0) return "NULL POINTER";
				if (isIndexing)
					return Read(remainingPath, memoryApi, pointedAddress + ptype.Pointee.Size * arrIndex, ptype.Pointee);
				else
					return Read(path, memoryApi, pointedAddress + ptype.Pointee.Size * arrIndex, ptype.Pointee);
			}

			if (type.Fields.TryGetValue(fieldName, out Field firstField))
			{
				return Read(remainingPath, memoryApi, address + firstField.offset, firstField.type);
			}
			else
			{
				return "INVALID FIELD NAME " + fieldName;
			}
		}

		public static string Read(string path, IMemoryApi memoryApi, SymbolSet symbols)
		{
			(string symbolName, string readPath) = GetFirstPathPartAndRemaining(path);
			Field? gfield = symbols!.Get(symbolName);
			if (gfield == null)
				return $"Unknown symbol {symbolName}";
			else
				return Read(readPath, memoryApi, gfield.offset, gfield.type);
		}

		public static int GetAddress(string path, IMemoryApi memoryApi, int address, FieldType type)
		{
			if (path == "")
			{
				return address;
			}

			string fieldName;
			string remainingPath;
			(fieldName, remainingPath) = GetFirstPathPartAndRemaining(path);

			if (type is ArrayType atype)
			{
				if (int.TryParse(fieldName, out int arrIndex))
				{
					if (atype.ArrayLength > 0 && arrIndex >= atype.ArrayLength)
						return -1;
					return GetAddress(remainingPath, memoryApi, address + atype.BaseType.Size * arrIndex, atype.BaseType);
				}
				else
					return -1;
			}
			else if (type is Pointer ptype)
			{
				int arrIndex = 0;
				bool isIndexing = int.TryParse(fieldName, out arrIndex);
				int pointedAddress = ptype.ReadPointedAddress(memoryApi, address);
				if (pointedAddress == 0)
				{
					if (remainingPath == "")
						return 0;
					else
						return -1;
				}
				if (isIndexing)
					return GetAddress(remainingPath, memoryApi, pointedAddress + ptype.Pointee.Size * arrIndex, ptype.Pointee);
				else
					return GetAddress(path, memoryApi, pointedAddress + ptype.Pointee.Size * arrIndex, ptype.Pointee);
			}

			if (type.Fields.TryGetValue(fieldName, out Field firstField))
			{
				return GetAddress(remainingPath, memoryApi, address + firstField.offset, firstField.type);
			}
			else
			{
				return -1;
			}
		}

		public static int GetAddress(string path, IMemoryApi memoryApi, SymbolSet symbols)
		{
			(string symbolName, string readPath) = GetFirstPathPartAndRemaining(path);
			Field? gfield = symbols!.Get(symbolName);
			if (gfield == null)
				return -1;
			else
				return GetAddress(readPath, memoryApi, gfield.offset, gfield.type);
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
