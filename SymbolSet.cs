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

		public string[] GetSuggestions(string path, FieldType? type)
		{
			if (type == null)
			{
				if (!path.Contains('.'))
					return symbols.Keys.ToArray();

				// Get the first type
				(string symbolName, path) = StructReader.GetFirstPathPartAndRemaining(path);
				if (symbols.TryGetValue(symbolName, out Field gfield))
					type = gfield.type;
				else
					return [];
			}

			// Get the last type
			(type, string invalidRemainder) = StructReader.GetLastValidType(path, type);
			if (invalidRemainder.Contains('.'))
				return [];

			// Inspect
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

		public FieldType GetExpectedType(string path, FieldType? baseType = null)
		{
			if (baseType == null)
			{
				// Get the first type
				(string symbolName, path) = StructReader.GetFirstPathPartAndRemaining(path);
				if (symbols.TryGetValue(symbolName, out Field gfield))
					baseType = gfield.type;
				else
					return Primitive_Void.Instance;
			}

			// Get the last type
			(FieldType type, string invalidRemainder) = StructReader.GetLastValidType(path, baseType);
			if (invalidRemainder.Contains('.'))
				return Primitive_Void.Instance;
			else
				return type;
		}
	}
}
