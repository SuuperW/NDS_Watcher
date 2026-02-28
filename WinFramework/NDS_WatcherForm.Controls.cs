using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;

namespace NDS_Watcher
{
	internal partial class NDS_WatcherForm
	{
		private MenuStrip MainToolStrip;
		private ToolStripMenuItem rememberSessionMenuItem;
		private ToolStripMenuItem loadSymbolsItem;
		private ToolStripMenuItem unloadSymbolsItem;
		private ToolStripMenuItem newWindowItem;

		private ToolStripProgressBar StatusBar;
		private ToolStripStatusLabel StatusLabel;

		private Button BigLoadButton;
		private InputRoll WatchesRoll;

		private List<Layout.UserLayoutForm> _ulfs = new();

		private void InitializeControls()
		{
			SuspendLayout();

			ClientSize = new(480, 300);
	
			MainToolStrip = new();
			Controls.Add(MainToolStrip);

			ToolStripMenuItem fileMenu = new("&File");
			ToolStripMenuItem loadLibraryItem = new("&Open types library");
			fileMenu.DropDownItems.Add(loadLibraryItem);
			loadLibraryItem.Click += LoadLibraryItem_Click;
			loadSymbolsItem = new("&Load symbols");
			fileMenu.DropDownItems.Add(loadSymbolsItem);
			loadSymbolsItem.Enabled = false;
			loadSymbolsItem.Click += LoadSymbolsItem_Click;
			unloadSymbolsItem = new("&Unload all symbols");
			fileMenu.DropDownItems.Add(unloadSymbolsItem);
			unloadSymbolsItem.Enabled = false;
			unloadSymbolsItem.Click += UnloadSymbolsItem_Click;

			newWindowItem = new("&New Window");
			fileMenu.DropDownItems.Add(newWindowItem);
			newWindowItem.Click += NewWindowItem_Click;
			newWindowItem.Enabled = false;
			MainToolStrip.Items.Add(fileMenu);

			StatusStrip statusStrip = new();
			Controls.Add(statusStrip);
			StatusBar = new();
			StatusBar.Style = ProgressBarStyle.Marquee;
			statusStrip.Items.Add(StatusBar);
			StatusLabel = new();
			statusStrip.Items.Add(StatusLabel);

			ToolStripMenuItem settingsMenu = new("&Settings");
			rememberSessionMenuItem = new("Remember session");
			rememberSessionMenuItem.Click += RememberSessionMenuItem_Click;
			settingsMenu.DropDownOpened += SettingsMenu_DropDownOpened;
			settingsMenu.DropDownItems.Add(rememberSessionMenuItem);
			MainToolStrip.Items.Add(settingsMenu);

			int clientHeight = ClientSize.Height - statusStrip.Height - MainToolStrip.Height;
			int clientWidth = ClientSize.Width;

			BigLoadButton = new()
			{
				Text = "Load types library",
				Top = 3 + MainToolStrip.Height,
				Left = 3,
				Width = clientHeight - 6,
				Height = clientWidth - 6,
			};
			BigLoadButton.Click += LoadLibraryItem_Click;
			Controls.Add(BigLoadButton);

			WatchesRoll = new();
			WatchesRoll.Top = 20 + MainToolStrip.Height;
			WatchesRoll.Left = Padding.Left + WatchesRoll.Margin.Left;
			WatchesRoll.Height = clientHeight - 24;
			WatchesRoll.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
			WatchesRoll.Visible = false;
			WatchesRoll.AllColumns.Add(new("Notes", 80, "Notes"));
			WatchesRoll.AllColumns.Add(new("Value", 140, "Value"));
			WatchesRoll.AllColumns.Add(new("Path", 200, "Path"));
			WatchesRoll.Width = WatchesRoll.AllColumns.Sum(c => c.Width);
			WatchesRoll.FullRowSelect = true;
			WatchesRoll.AllowColumnReorder = true;
			WatchesRoll.AllowColumnResize = true;
			WatchesRoll.QueryItemText += WatchesRoll_QueryItemText;
			Controls.Add(WatchesRoll);

			ContextMenuStrip watchesContextMenu = new();
			WatchesRoll.ContextMenuStrip = watchesContextMenu;
			watchesContextMenu.Items.Add("Add New", null, NewWatch_Click);

			SetStatus(null);

			ResumeLayout();
			//PerformLayout();
		}

		private void NewWindowItem_Click(object sender, EventArgs e)
		{
			Layout.UserLayoutForm ulf = new(this);
			ulf.Show();
			_ulfs.Add(ulf);

			ulf.FormClosed += (s, e) => _ulfs.Remove(ulf);
		}

		private void WatchesRoll_QueryItemText(int index, RollColumn column, out string text, ref int offsetX, ref int offsetY)
		{
			if (index < 0 || index >= PrimaryWatches.Count)
			{
				text = "";
				return;
			}

			text = column.Name switch
			{
				"Notes" => PrimaryWatches[index].Notes,
				"Value" => PrimaryWatches[index].Update(memoryApi).Read(),
				"Path" => PrimaryWatches[index].Path,
				_ => "",
			};
		}

		private void NewWatch_Click(object sender, EventArgs e)
		{
			NW_WatchEditor editor = new(typeLibrary, symbols, new NW_Watch("", symbols));
			if (editor.ShowDialog() == DialogResult.Cancel) return;

			PrimaryWatches.Add((NW_Watch)editor.Watch);
			WatchesRoll.RowCount = PrimaryWatches.Count;
		}

		private void RememberSessionMenuItem_Click(object sender, EventArgs e)
		{
			Settings.RememberLastSession = !Settings.RememberLastSession;
			if (Settings.RememberLastSession)
			{
				Settings.LastLibrarys = CurrentLibraries.ToList();
				Settings.LastSymbolsFiles = CurrentSymbols.ToList();
			}
		}

		private void SetStatus(string? status)
		{
			if (status == null)
			{
				StatusBar.Visible = false;
				StatusLabel.Text = "";
			}
			else
			{
				StatusBar.Visible = true;
				StatusLabel.Text = status;
			}
		}

		private void UnloadSymbolsItem_Click(object sender, EventArgs e)
		{
			symbols = new();
			CurrentSymbols.Clear();
			if (Settings.RememberLastSession) Settings.LastSymbolsFiles.Clear();
		}

		private void LoadSymbolsItem_Click(object sender, EventArgs e)
		{
			// get file from user
			Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog dialog = new()
			{
				InitialDirectory = GetInitialSymbolDirectory(),
			};
			if (dialog.ShowDialog() == Microsoft.WindowsAPICodePack.Dialogs.CommonFileDialogResult.Cancel)
				return;

			// load library
			LoadSymbols(dialog.FileName);

			// update UI
			UpdateUIAfterLibraryLoad();
		}
		public string GetInitialSymbolDirectory()
		{
			bool shouldUseRecent = (!Settings.RememberLastSession || Settings.LastSymbolsFiles.Count == 0) && LastOpenedSymbolsFile != null;
			if (shouldUseRecent)
				return Directory.GetParent(LastOpenedSymbolsFile).FullName;
			else if (Settings.LastSymbolsFiles.Count != 0)
				return Directory.GetParent(Settings.LastSymbolsFiles[Settings.LastSymbolsFiles.Count - 1]).FullName;
			else
				return Config!.PathEntries.ExternalToolsAbsolutePath();
		}

		private void LoadLibraryItem_Click(object sender, EventArgs e)
		{
			// get library from user
			Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog dialog = new()
			{
				InitialDirectory = GetInitialLibraryDirectory(),
				IsFolderPicker = true,
			};
			if (dialog.ShowDialog() == Microsoft.WindowsAPICodePack.Dialogs.CommonFileDialogResult.Cancel)
				return;

			// load library
			LoadLibrary(dialog.FileName);

			// update UI
			UpdateUIAfterLibraryLoad();
		}

		private void UpdateUIAfterLibraryLoad()
		{
			BigLoadButton.Visible = false;
			WatchesRoll.Visible = true;
			loadSymbolsItem.Enabled = true;
			unloadSymbolsItem.Enabled = true;
			newWindowItem.Enabled = true;
		}
		private string GetInitialLibraryDirectory()
		{
			bool shouldUseRecent = (!Settings.RememberLastSession || Settings.LastLibrarys.Count == 0) && LastOpenedLibraryDir != null;
			if (shouldUseRecent)
				return Directory.GetParent(LastOpenedLibraryDir).FullName;
			else if (Settings.LastLibrarys.Count != 0)
				return Directory.GetParent(Settings.LastLibrarys[Settings.LastLibrarys.Count - 1]).FullName;
			else
				return Config!.PathEntries.ExternalToolsAbsolutePath();
		}

		private void SettingsMenu_DropDownOpened(object sender, EventArgs e)
		{
			rememberSessionMenuItem.Checked = Settings.RememberLastSession;
		}
	}
}
