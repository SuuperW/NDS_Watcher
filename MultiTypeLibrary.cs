using System.Collections.Generic;
using System.Linq;

namespace NDS_Watcher
{
	public class MultiTypeLibrary : ITypeLibrary
	{
		public List<TypeLibrary> libraries = new();

		public FieldType? GetType(string name)
		{
			foreach (TypeLibrary lib in libraries)
			{
				FieldType? t = lib.GetType(name);
				if (t != null) return t;
			}
			return null;
		}

		public IEnumerable<string> EnumerateTypeNames()
		{
			IEnumerable<string> ret = libraries[0].EnumerateTypeNames();
			for (int i = 1; i < libraries.Count; i++)
				ret.Concat(libraries[i].EnumerateTypeNames());
			return ret;
		}
	}
}
