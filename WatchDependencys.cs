using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BizHawk.Client.Common;

namespace NDS_Watcher
{
	public class WatchDependencys
	{
		public required ITypeLibrary typeLibrary;
		public required SymbolSet symbols;
		public required IMemoryApi memory;
	}
}
