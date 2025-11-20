using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NDS_Watcher
{
	public class MultiTypeLibrary : ITypeLibrary
	{
		public List<TypeLibrary> libraries = new();
		public Dictionary<string, Field> symbols = new();

		public FieldType? GetType(string name)
		{
			foreach (TypeLibrary lib in libraries)
			{
				FieldType? t = lib.GetType(name);
				if (t != null) return t;
			}
			return null;
		}

		public string[] GetSuggestions(string path)
		{
			if (!path.Contains('.'))
				return symbols.Keys.ToArray();

			(string symbolName, string remainingPath) = StructReader.GetFirstPathPartAndRemaining(path);

			if (symbols.TryGetValue(symbolName, out Field gfield))
			{
				StructReader reader = new(gfield.offset, gfield.type);
				(FieldType type, string nextField) = reader.GetLastValidType(remainingPath);
				if (nextField.Contains('.'))
					return [];
				if (type is ArrayType atype)
				{
					string[] ret = new string[atype.ArrayLength];
					for (int i = 0; i < ret.Length; i++)
						ret[i] = i.ToString();
					return ret;
				}
				else if (type is Pointer ptype)
				{
					return ptype.Pointee.Fields.Keys.Concat([ "#" ]).ToArray();
				}
				return type.Fields.Keys.ToArray();
			}
			else
				return [];
		}

		public string ReadFromGlobal(string path)
		{
			if (path.Length == 0)
				return "";

			(string symbolName, string remainingPath) = StructReader.GetFirstPathPartAndRemaining(path);

			if (symbols.TryGetValue(symbolName, out Field gfield))
			{
				StructReader reader = new(gfield.offset, gfield.type);
				return reader.Read(remainingPath);
			}
			else
			{
				return $"Unknown symbol {symbolName}";
			}
		}
	}
}
