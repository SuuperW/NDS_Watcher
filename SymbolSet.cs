using System.Collections.Generic;
using System.Linq;

namespace NDS_Watcher
{
	public class SymbolSet
	{
		private Dictionary<string, Field> symbols = new();

		public void Add(string name, Field field)
		{
			symbols.Add(name, field);
		}

		public Field? Get(string name)
		{
			if (symbols.TryGetValue(name, out Field f))
				return f;
			else
				return null;
		}

		public string[] GetSuggestions(string path)
		{
			if (!path.Contains('.'))
				return symbols.Keys.ToArray();

			(string symbolName, string remainingPath) = StructReader.GetFirstPathPartAndRemaining(path);

			if (symbols.TryGetValue(symbolName, out Field gfield))
			{
				(FieldType type, string invalidRemainder) = StructReader.GetLastValidType(remainingPath, gfield.type);
				if (invalidRemainder.Contains('.'))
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

		public string[] GetSuggestions(string path, Field? globalField)
		{
			if (globalField == null) return GetSuggestions(path);

			(FieldType type, string invalidRemainder) = StructReader.GetLastValidType(path, globalField.type);
			if (invalidRemainder.Contains('.'))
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

	}
}
