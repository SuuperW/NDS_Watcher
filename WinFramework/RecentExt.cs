using System;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk.ToolExtensions;

namespace NDS_Watcher
{
	internal static class RecentExt
	{
		public static void MakeItem(RecentFiles recents, ToolStripMenuItem parentMenu, IDialogParent dialogParent, Action<string> loadCallback)
		{
			ToolStripMenuItem recentItem = new("&Recent files");
			parentMenu.DropDownItems.Add(recentItem);
			void thing()
			{
				ToolStripItem[] items = recents.RecentMenu(dialogParent, loadCallback, "Layout", true);
				recentItem.DropDownItems.Clear();
				foreach (ToolStripItem item in items)
				{
					if (!item.Text.Contains("Autoload"))
						recentItem.DropDownItems.Add(item);
				}
			}
			thing();
			parentMenu.DropDownOpened += (_, _) => thing();
		}
	}
}
