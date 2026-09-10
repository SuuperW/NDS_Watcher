using BizHawk.Client.Common;

namespace NDS_Watcher
{
	public class NW_ToolSettings
	{
		// TODO: Some uses of this need to switch to setting a new "changed" value, since the thing changing isn't a global
		public bool RememberLastSession { get; set; } = false;

		public bool AutoLoadLibrarys { get; set; } = true;

		public string[] LastLibrarySet { get; set; } = [];

		public string[] LastSessionLayouts { get; set; } = [];

		public RecentFiles RecentUserLayouts { get; set; } = new();
	}
}
