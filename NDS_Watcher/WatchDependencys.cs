using BizHawk.Client.Common;

using NDS_Watcher.Layout;

using LibNW;

namespace NDS_Watcher
{
	public class WatchDependencys
	{
		public required ITypeLibrary typeLibrary;
		public required SymbolSet symbols;

		private UserLayoutForm _ownerForm;
		public IMemoryApi Memory => _ownerForm.MemoryApi;

		public WatchDependencys(UserLayoutForm ownerForm)
		{
			_ownerForm = ownerForm;
		}
	}
}
