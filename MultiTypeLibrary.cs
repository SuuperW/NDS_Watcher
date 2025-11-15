using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NDS_Watcher
{
	internal class MultiTypeLibrary : ITypeLibrary
	{
		public List<TypeLibrary> Libraries = new();

		public FieldType? GetType(string name)
		{
			foreach (TypeLibrary lib in Libraries)
			{
				FieldType? t = lib.GetType(name);
				if (t != null) return t;
			}
			return null;
		}
	}
}
