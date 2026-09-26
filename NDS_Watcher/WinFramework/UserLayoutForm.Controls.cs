using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;

namespace NDS_Watcher.Layout
{
	public partial class UserLayoutForm
	{
		private MenuStrip _mainToolStrip;
		private ContextMenuStrip _rightClickMenu;
		private List<ToolStripItem> _rightClickMenuWatchItems;
		private ToolStripMenuItem _watchesMenu;

		private ToolStripMenuItem _saveItem;
		private ToolStripMenuItem _saveAsItem;

		private ToolStripMenuItem _newWindowWithLibrarysItem;
		private ToolStripMenuItem _newWindowItem;
		private ToolStripMenuItem _openDebuggerItem;

		private ToolStripMenuItem _rcAddressItem;
		private ToolStripMenuItem _resizeItem;

		private ToolStripMenuItem _rememberSessionMenuItem;
		private ToolStripMenuItem _autoLoadLibrarysMenuItem;

		private ToolStripItem _rcSeparator = new ToolStripSeparator();
		private List<ToolStripItem> _rcContainerItems = new();

		private ContextMenuStrip _formRightClickMenu;

		private Button _bigLoadButton;

		private void InitializeControls()
		{
			_mainToolStrip = new();
			Controls.Add(_mainToolStrip);

			MakeFileMenu();
			MakeWatchesMenu();
			MakeSettingsMenu();
			MakeRightClickMenu();

			int clientWidth = ClientSize.Width;
			int clientHeight = ClientSize.Height - _mainToolStrip!.Height;

			_bigLoadButton = new()
			{
				Text = "Load library",
				Top = 3 + _mainToolStrip.Height,
				Left = 3,
				Width = clientWidth - 6,
				Height = clientHeight - 6,
			};
			_bigLoadButton.Click += LoadLibraryItem_Click;
			Controls.Add(_bigLoadButton);
		}

		private void MakeFileMenu()
		{
			// save+load
			ToolStripMenuItem fileMenu = new("&File");
			_mainToolStrip.Items.Add(fileMenu);
			_saveItem = new("&Save layout");
			fileMenu.DropDownItems.Add(_saveItem);
			_saveItem.Click += SaveItem_Click;
			_saveAsItem = new("S&ave layout as...");
			fileMenu.DropDownItems.Add(_saveAsItem);
			_saveAsItem.Click += SaveAsItem_Click;
			ToolStripMenuItem loadLayoutItem = new("&Load layout...");
			fileMenu.DropDownItems.Add(loadLayoutItem);
			loadLayoutItem.Click += LoadLayoutItem_Click;
			RecentExt.MakeItem(Settings.RecentUserLayouts, fileMenu, this, LoadLayout);

			_saveItem.Enabled = false;
			_saveAsItem.Enabled = false;

			fileMenu.DropDownItems.Add(new ToolStripSeparator());
			
			// library
			ToolStripMenuItem loadLibraryItem = new("&Open types library");
			fileMenu.DropDownItems.Add(loadLibraryItem);
			loadLibraryItem.Click += LoadLibraryItem_Click;

			// window
			ToolStripMenuItem windowsMenu = new("&Window");
			_mainToolStrip.Items.Add(windowsMenu);
			_newWindowItem = new("&New Window");
			windowsMenu.DropDownItems.Add(_newWindowItem);
			_newWindowItem.Click += NewWindowItem_Click;
			_newWindowItem.Enabled = false;
			_newWindowWithLibrarysItem = new("New window &with librarys");
			windowsMenu.DropDownItems.Add(_newWindowWithLibrarysItem);
			_newWindowWithLibrarysItem.Enabled = false;
			_newWindowWithLibrarysItem.Click += NewWindowWithLibrarysItem_Click;
			_openDebuggerItem = new("Open &debugger");
			windowsMenu.DropDownItems.Add(_openDebuggerItem);
			_openDebuggerItem.Click += _openDebuggerItem_Click;
		}

		private void _openDebuggerItem_Click(object sender, EventArgs e)
		{
			DebugForm form = new()
			{
				core = DebugCore,
				memory = MemoryApi,
			};
			form.FormClosed += (_, _) => _debugForms.Remove(form);
			form.Show();
			_debugForms.Add(form);
		}

		private void MakeWatchesMenu()
		{
			_watchesMenu = new("&Watches");
			_mainToolStrip.Items.Add(_watchesMenu);
			_watchesMenu.DropDownOpened += (_,_) => ClearRightClickContainer();
			_watchesMenu.Enabled = false;

			foreach (ToolStripItem item in MakeWatchCreationItems())
				_watchesMenu.DropDownItems.Add(item);
		}

		private void MakeSettingsMenu()
		{
			ToolStripMenuItem settingsMenu = new("&Settings");
			_mainToolStrip.Items.Add(settingsMenu);
			settingsMenu.DropDownOpened += SettingsMenu_DropDownOpened;

			_rememberSessionMenuItem = new("Remember session");
			_rememberSessionMenuItem.Click += RememberSessionMenuItem_Click;
			settingsMenu.DropDownItems.Add(_rememberSessionMenuItem);

			_autoLoadLibrarysMenuItem = new("&Autoload librarys");
			_autoLoadLibrarysMenuItem.Click += AutoloadLibrarysMenuItem_Click;
			settingsMenu.DropDownItems.Add(_autoLoadLibrarysMenuItem);

			// other settings will be set only on the main window, by BizHawk
		}

		private void MakeRightClickMenu()
		{
			_rightClickMenu = new();
			_rightClickMenu.Opened += _rightClickMenu_Popup;
			_rcAddressItem = new("Copy &Address: x");
			_rightClickMenu.Items.Add(_rcAddressItem);
			_rcAddressItem.Click += _rcAddressItem_Click;

			ToolStripMenuItem deleteWatchItem = new("&Delete");
			_rightClickMenu.Items.Add(deleteWatchItem);
			deleteWatchItem.Click += DeleteWatch_Click;

			ToolStripMenuItem editWatchItem = new("&Edit...");
			_rightClickMenu.Items.Add(editWatchItem);
			editWatchItem.Click += EditWatch_Click;

			ToolStripMenuItem moveWatchItem = new("&Move");
			_rightClickMenu.Items.Add(moveWatchItem);
			moveWatchItem.Click += MoveWatch_Click;

			_resizeItem = new("Re&size");
			_rightClickMenu.Items.Add(_resizeItem);
			_resizeItem.Click += ResizeItem_Click;
			
			ToolStripMenuItem duplicateGroupItem = new("Duplicate...");
			_rightClickMenu.Items.Add(duplicateGroupItem);
			duplicateGroupItem.Click += DuplicateGroup_Click;

			_formRightClickMenu = new();
			foreach (ToolStripItem item in MakeWatchCreationItems())
				_formRightClickMenu.Items.Add(item);

			_rightClickMenuWatchItems = MakeWatchCreationItems();
			_rightClickMenuWatchItems.Insert(0, new ToolStripSeparator());
			foreach (ToolStripItem item in _rightClickMenuWatchItems)
				_rightClickMenu.Items.Add(item);
			_rightClickMenu.Items.Add(_rcSeparator);

			_formRightClickMenu.Opened += (_,_) => ClearRightClickContainer();
			this.ContextMenuStrip = _formRightClickMenu;
		}

		private List<ToolStripItem> MakeWatchCreationItems()
		{
			List<ToolStripItem> list = new();
			list.Add(new ToolStripMenuItem("&New Watch...", null, NewWatchItem_Click));
			//list.Add(new ToolStripMenuItem("New &Allocation Watch...", null, NewAllocWatchItem_Click));
			list.Add(new ToolStripMenuItem("New &Group...", null, NewGroup_Click));
			list.Add(new ToolStripMenuItem("New &List", null, NewList_Click));

			return list;
		}

		#region "Right-click"
		private void MakeNewRightClickItem()
		{
			int index = _rcContainerItems.Count;
			ToolStripMenuItem item = new("", null, (_,_) => _rightClickedContainer!.MenuActions[index].Action());
			_rcContainerItems.Add(item);
			_rightClickMenu.Items.Add(item);
		}

		private void _rightClickMenu_Popup(object sender, EventArgs e)
		{
			if (_rightClickedContainer == null) return;

			if (_rightClickedContainer.Watch is IWatch watch)
			{
				_rcAddressItem.Text = $"Copy &Address: {GetWatchAddress(watch)}";
				_rcAddressItem.Visible = true;
			}
			else
			{
				_rcAddressItem.Visible = false;
			}

			_resizeItem.Visible = _rightClickedContainer is WatchGroupContainer or WatchListContainer;

			bool watchItemsVisible = _rightClickedContainer is WatchGroupContainer;
			foreach (ToolStripItem item in _rightClickMenuWatchItems)
				item.Visible = watchItemsVisible;

			if (_rightClickedContainer.MenuActions.Count == 0)
			{
				_rcSeparator.Visible = false;
				for (int i = 0; i < _rcContainerItems.Count; i++)
					_rcContainerItems[i].Visible = false;
			}
			else
			{
				_rcSeparator.Visible = true;
				while (_rcContainerItems.Count < _rightClickedContainer.MenuActions.Count)
					MakeNewRightClickItem();
				for (int i = 0; i < _rightClickedContainer.MenuActions.Count; i++)
				{
					_rcContainerItems[i].Visible = true;
					_rcContainerItems[i].Text = _rightClickedContainer.MenuActions[i].Label;
				}
				for (int i = _rightClickedContainer.MenuActions.Count; i < _rcContainerItems.Count; i++)
					_rcContainerItems[i].Visible = false;
			}
		}

		private void DeleteWatch_Click(object sender, EventArgs e)
		{
			if (_rightClickedContainer == null) return;
			RemoveChild(_rightClickedContainer);
		}
		private void EditWatch_Click(object sender, EventArgs e)
		{
			if (_rightClickedContainer?.Watch != null)
				EditWatch(_rightClickedContainer.Watch);
		}

		private void ResizeItem_Click(object sender, EventArgs e)
		{
			if (_rightClickedContainer is WatchGroupContainer gc)
				BeginResize(gc);
		}

		private void MoveWatch_Click(object sender, EventArgs e)
		{
			if (_rightClickedContainer == null) return;
			BeginDrag(_rightClickedContainer);
		}

		private void _rcAddressItem_Click(object sender, EventArgs e)
		{
			IWatch? watch = _rightClickedContainer?.Watch;
			if (watch != null)
				Clipboard.SetText(GetWatchAddress(watch));
		}

		private void DuplicateGroup_Click(object sender, EventArgs e)
		{
			if (_rightClickedContainer == null) return;
			ContainerCreatedManually(_rightClickedContainer.Clone(_rightClickedContainer.Parent!));
		}
		#endregion

		#region "menu"
		private void NewAllocWatchItem_Click(object sender, EventArgs e)
		{
			throw new NotImplementedException();
		}

		private void LoadLayoutItem_Click(object sender, EventArgs e)
		{
			string mostRecent = Settings.RecentUserLayouts.MostRecent;
			string initialPath;
			if (mostRecent.Length > 0)
				initialPath = Path.GetDirectoryName(mostRecent);
			else
				initialPath = Config!.PathEntries.ExternalToolsAbsolutePath();

			OpenFileDialog ofd = new()
			{
				InitialDirectory = initialPath,
				Filter = "JSON files|*.json",
			};
			if (ofd.ShowDialog() == DialogResult.Cancel)
				return;

			LoadLayout(ofd.FileName);
		}

		private void SaveAsItem_Click(object sender, EventArgs e)
		{
			string mostRecent = Settings.RecentUserLayouts.MostRecent;
			string initialPath;
			if (mostRecent.Length > 0)
				initialPath = Path.GetDirectoryName(mostRecent);
			else
				initialPath = Config!.PathEntries.ExternalToolsAbsolutePath();

			SaveFileDialog sfd = new()
			{
				InitialDirectory = initialPath,
				Filter = "JSON files|*.json",
			};
			if (sfd.ShowDialog() == DialogResult.Cancel)
				return;

			Save(sfd.FileName);
		}

		private void SaveItem_Click(object sender, EventArgs e)
		{
			if (filename == null)
				SaveAsItem_Click(sender, e);
			else
				Save(filename);
		}

		private void NewWatchItem_Click(object sender, EventArgs e)
		{
			IContainer cparent = GetContainerParent();
			NW_WatchEditor editor = new(_deps, new NW_Watch("", _deps.symbols, cparent.Watch));
			if (editor.ShowDialog() == DialogResult.OK)
			{
				BasicWatchContainer label = new((NW_Watch)editor.Watch, cparent) { Text = "UNREAD" };
				ContainerCreatedManually(label);
			}
		}

		private void NewGroup_Click(object sender, EventArgs e)
		{
			IContainer parent = GetContainerParent();
			NW_WatchEditor editor = new(_deps, new TypeOverrideWatch(parent.Watch, _deps.symbols));
			if (editor.ShowDialog() == DialogResult.OK)
			{
				WatchGroupContainer newGroup = new(parent, editor.Watch);
				ContainerCreatedManually(newGroup);
			}
		}

		private void NewList_Click(object sender, EventArgs e)
		{
			IContainer parent = GetContainerParent();
			WatchListContainer container = new(parent, _deps);
			ContainerCreatedManually(container);
		}

		private string GetInitialLibraryDirectory()
		{
			string? last = _currentLibraries.LastOrDefault() ?? Settings.LastLibrarySet.LastOrDefault();
			if (last != null)
				return Directory.GetParent(last).FullName;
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
		}

		private void NewWindowItem_Click(object sender, EventArgs e)
		{
			UserLayoutForm ulf = new(_primaryWindow);
			ulf.Show();
			AddWindow(ulf);
		}

		private void NewWindowWithLibrarysItem_Click(object sender, EventArgs e)
		{
			UserLayoutForm ulf = new(_primaryWindow);
			foreach (string libraryPath in _currentLibraries)
				ulf.LoadLibrary(libraryPath);
			ulf.Show();
			AddWindow(ulf);
		}

		private void SettingsMenu_DropDownOpened(object sender, EventArgs e)
		{
			_rememberSessionMenuItem.Checked = Settings.RememberLastSession;
			_autoLoadLibrarysMenuItem.Checked = Settings.AutoLoadLibrarys;
		}

		private void RememberSessionMenuItem_Click(object sender, EventArgs e)
		{
			Settings.RememberLastSession = !Settings.RememberLastSession;
		}

		private void AutoloadLibrarysMenuItem_Click(object sender, EventArgs e)
		{
			Settings.AutoLoadLibrarys = !Settings.AutoLoadLibrarys;
		}
		#endregion

		private void UpdateUIAfterLibraryLoad()
		{
			_newWindowWithLibrarysItem.Enabled = true;
			_watchesMenu.Enabled = true;
			_saveAsItem.Enabled = true;
			_saveItem.Enabled = true;
			_newWindowItem.Enabled = true;

			if (_bigLoadButton != null)
				_bigLoadButton.Visible = false;
		}

		private void Container_DoubleClick(object sender, EventArgs e)
		{
			IContainer container = (IContainer)sender;
			if (container.Watch != null)
				EditWatch(container.Watch);
		}

		private void Container_MouseUp(object sender, MouseEventArgs e) => EndMosueMoveAction();
		private void Container_MouseDown(object sender, MouseEventArgs e)
		{
			IContainer container = (IContainer)sender;

			if (ModifierKeys == Keys.Alt)
				BeginDrag(container);
			else if (e.Button == MouseButtons.Right)
				_rightClickedContainer = container;
		}
		private void Container_MouseMove(object sender, MouseEventArgs e)
		{
			Control control = (Control)sender;
			Point x = e.Location;
			while (control != this)
			{
				x = new(x.X + control.Location.X, x.Y + control.Location.Y);
				control = control.Parent;
			}
			_mouseMoveAction?.Invoke(x);
			_lastMouse = x;
		}

		protected override void OnClick(EventArgs e)
		{
			base.OnClick(e);
			ActiveControl = null;
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			base.OnMouseMove(e);
			_mouseMoveAction?.Invoke(e.Location);

			_lastMouse = e.Location;
		}
		protected override void OnMouseUp(MouseEventArgs e)
		{
			base.OnMouseUp(e);
			EndMosueMoveAction();
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			base.OnMouseLeave(e);
			_firstMove = true; // don't move when we re-enter somewhere else
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			base.OnKeyDown(e);
			if (_draggedContainer == null) return;

			if (_mouseMoveAction == DoDrag)
			{
				if (e.KeyCode == Keys.Left)
					_draggedContainer.TopControl.Left--;
				else if (e.KeyCode == Keys.Right)
					_draggedContainer.TopControl.Left++;
				else if (e.KeyCode == Keys.Up)
					_draggedContainer.TopControl.Top--;
				else if (e.KeyCode == Keys.Down)
					_draggedContainer.TopControl.Top++;
			}
			else if (_mouseMoveAction == DoResize)
			{
				if (e.KeyCode == Keys.Left)
					_draggedContainer.TopControl.Width--;
				else if (e.KeyCode == Keys.Right)
					_draggedContainer.TopControl.Width++;
				else if (e.KeyCode == Keys.Up)
					_draggedContainer.TopControl.Height--;
				else if (e.KeyCode == Keys.Down)
					_draggedContainer.TopControl.Height++;
			}
		}

		protected override void OnPreviewKeyDown(PreviewKeyDownEventArgs e)
		{
			base.OnPreviewKeyDown(e);
			e.IsInputKey = true; // prevent stupid text selection
		}
	}
}
