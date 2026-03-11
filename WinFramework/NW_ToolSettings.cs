using BizHawk.Client.Common;

namespace NDS_Watcher
{
	public class NW_ToolSettings
	{
		// TODO: Some uses of this need to switch to setting a new "changed" value, since the thing changing isn't a global
		public bool RememberLastSession { get; set; } = true;

		public RecentFiles RecentUserLayouts { get; set; } = new();
	}
}
