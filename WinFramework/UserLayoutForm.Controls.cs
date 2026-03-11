using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;

namespace NDS_Watcher.Layout
{
	public partial class UserLayoutForm
	{
		private MenuStrip _mainToolStrip;
		private ContextMenu _rightClickMenu;
		private ToolStripMenuItem _watchesMenu;

		private ToolStripMenuItem _saveItem;
		private ToolStripMenuItem _saveAsItem;

		private MenuItem _rcAddressItem;
		private MenuItem _groupNewBasicWatchItem;
		private MenuItem _groupNewGroupWatchItem;
		private MenuItem _resizeItem;

		private ToolStripMenuItem _rememberSessionMenuItem;
		private ToolStripMenuItem _loadSymbolsItem;
		private ToolStripMenuItem _unloadSymbolsItem;
		private ToolStripMenuItem _newWindowItem;

		private MenuItem _rcSeparator = new("-");
		private List<MenuItem> _rcContainerItems = new();

		private ContextMenu _formRightClickMenu;

		private Button? _bigLoadButton;

		private void InitializeCommonMenus()
		{
			_mainToolStrip = new();
			Controls.Add(_mainToolStrip);

			MakeFileMenu();
			MakeWatchesMenu();
			MakeSettingsMenu();
			MakeRightClickMenu();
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
			ToolStripMenuItem loadItem = new("&Load layout...");
			fileMenu.DropDownItems.Add(loadItem);
			loadItem.Click += LoadItem_Click;
			RecentExt.MakeItem(Settings.RecentUserLayouts, fileMenu, this, LoadLayout);

			_saveItem.Enabled = false;
			_saveAsItem.Enabled = false;

			fileMenu.DropDownItems.Add(new ToolStripSeparator());
			
			// library
			ToolStripMenuItem loadLibraryItem = new("&Open types library");
			fileMenu.DropDownItems.Add(loadLibraryItem);
			loadLibraryItem.Click += LoadLibraryItem_Click;
			_loadSymbolsItem = new("&Load symbols");
			fileMenu.DropDownItems.Add(_loadSymbolsItem);
			_loadSymbolsItem.Enabled = false;
			_loadSymbolsItem.Click += LoadSymbolsItem_Click;
			_unloadSymbolsItem = new("&Unload all symbols");
			fileMenu.DropDownItems.Add(_unloadSymbolsItem);
			_unloadSymbolsItem.Enabled = false;
			_unloadSymbolsItem.Click += UnloadSymbolsItem_Click;

			// window
			_newWindowItem = new("&New Window");
			fileMenu.DropDownItems.Add(_newWindowItem);
			_newWindowItem.Click += NewWindowItem_Click;
			_newWindowItem.Enabled = false;
		}

		private void MakeWatchesMenu()
		{
			_watchesMenu = new("&Watches");
			_mainToolStrip.Items.Add(_watchesMenu);
			ToolStripMenuItem newWatchItem = new("&New Watch...");
			_watchesMenu.DropDownItems.Add(newWatchItem);
			newWatchItem.Click += NewWatchItem_Click;
			ToolStripMenuItem newAllocWatchItem = new("New &Allocation Watch...");
			//_watchesMenu.DropDownItems.Add(newAllocWatchItem);
			newAllocWatchItem.Click += NewAllocWatchItem_Click;
			ToolStripMenuItem newWatchGroupItem = new("New &Group...");
			_watchesMenu.DropDownItems.Add(newWatchGroupItem);
			newWatchGroupItem.Click += NewGroup_Click;
			ToolStripMenuItem newWatchListItem = new("New &List");
			_watchesMenu.DropDownItems.Add(newWatchListItem);
			newWatchListItem.Click += NewList_Click;

			_watchesMenu.DropDownOpened += (_,_) => ClearRightClickContainer();
			_watchesMenu.Enabled = false;
		}

		private void MakeSettingsMenu()
		{
			ToolStripMenuItem settingsMenu = new("&Settings");
			_rememberSessionMenuItem = new("Remember session");
			_rememberSessionMenuItem.Click += RememberSessionMenuItem_Click;
			settingsMenu.DropDownOpened += SettingsMenu_DropDownOpened;
			settingsMenu.DropDownItems.Add(_rememberSessionMenuItem);
			_mainToolStrip.Items.Add(settingsMenu);

			// other settings will be set only on the main window, by BizHawk
		}

		private void MakeRightClickMenu()
		{
			_rightClickMenu = new();
			_rightClickMenu.Popup += _rightClickMenu_Popup;
			_rcAddressItem = new("Copy &Address: x");
			_rightClickMenu.MenuItems.Add(_rcAddressItem);
			_rcAddressItem.Click += _rcAddressItem_Click;

			MenuItem deleteWatchItem = new("&Delete");
			_rightClickMenu.MenuItems.Add(deleteWatchItem);
			deleteWatchItem.Click += DeleteWatch_Click;

			MenuItem editWatchItem = new("&Edit...");
			_rightClickMenu.MenuItems.Add(editWatchItem);
			editWatchItem.Click += EditWatch_Click;

			MenuItem moveWatchItem = new("&Move");
			_rightClickMenu.MenuItems.Add(moveWatchItem);
			moveWatchItem.Click += MoveWatch_Click;

			_resizeItem = new("Re&size");
			_rightClickMenu.MenuItems.Add(_resizeItem);
			_resizeItem.Click += ResizeItem_Click;
			
			MenuItem duplicateGroupItem = new("Duplicate...");
			_rightClickMenu.MenuItems.Add(duplicateGroupItem);
			duplicateGroupItem.Click += DuplicateGroup_Click;

			_formRightClickMenu = new();
			MenuItem newBasicWatchItem_rc = new("&New Watch...");
			_formRightClickMenu.MenuItems.Add(newBasicWatchItem_rc);
			newBasicWatchItem_rc.Click += NewWatchItem_Click;
			MenuItem newWatchGroupItem_rc = new("New &Group...");
			_formRightClickMenu.MenuItems.Add(newWatchGroupItem_rc);
			newWatchGroupItem_rc.Click += NewGroup_Click;

			_groupNewBasicWatchItem = newBasicWatchItem_rc.CloneMenu();
			_groupNewGroupWatchItem = newWatchGroupItem_rc.CloneMenu();
			_rightClickMenu.MenuItems.Add(_groupNewBasicWatchItem);
			_rightClickMenu.MenuItems.Add(_groupNewGroupWatchItem);
			_rightClickMenu.MenuItems.Add(_rcSeparator);

			_formRightClickMenu.Popup += (_,_) => ClearRightClickContainer();
			this.ContextMenu = _formRightClickMenu;
		}

		#region "Right-click"
		private void MakeNewRightClickItem()
		{
			int index = _rcContainerItems.Count;
			MenuItem item = new("", (_,_) => _rightClickedContainer!.MenuActions[index].Action());
			_rcContainerItems.Add(item);
			_rightClickMenu.MenuItems.Add(item);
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
			_groupNewBasicWatchItem.Visible
				= _groupNewGroupWatchItem.Visible
				= _rightClickedContainer is WatchGroupContainer;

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

		private void LoadItem_Click(object sender, EventArgs e)
		{
			string mostRecent = Settings.RecentUserLayouts.MostRecent;
			string initialPath;
			if (mostRecent.Length > 0)
				initialPath = Path.GetDirectoryName(mostRecent);
			else
				initialPath = GetInitialSymbolDirectory();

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
				initialPath = GetInitialSymbolDirectory();

			SaveFileDialog sfd = new()
			{
				InitialDirectory = initialPath,
				Filter = "Layout files|*.nwl",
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
			if (_currentLibraries.Count != 0)
				return Directory.GetParent(_currentLibraries[_currentLibraries.Count - 1]).FullName;

			string? last = _primaryWindow.lastOpenedLibraryDir;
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

			// update UI
			UpdateUIAfterLibraryLoad();
		}

		public string GetInitialSymbolDirectory()
		{
			if (_currentSymbols.Count != 0)
				return Directory.GetParent(_currentSymbols[_currentSymbols.Count - 1]).FullName;
			
			string? last = _primaryWindow.lastOpenedSymbolsFile;
			if (last != null)
				return Directory.GetParent(last).FullName;
			else
				return Config!.PathEntries.ExternalToolsAbsolutePath();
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
		}

		private void UnloadSymbolsItem_Click(object sender, EventArgs e)
		{
			_deps.symbols = new();
			_currentSymbols.Clear();
		}

		private void NewWindowItem_Click(object sender, EventArgs e)
		{
			UserLayoutForm ulf = new(_primaryWindow, _deps);
			ulf.Show();
			AddWindow(ulf);
		}

		private void SettingsMenu_DropDownOpened(object sender, EventArgs e)
		{
			_rememberSessionMenuItem.Checked = Settings.RememberLastSession;
		}

		private void RememberSessionMenuItem_Click(object sender, EventArgs e)
		{
			Settings.RememberLastSession = !Settings.RememberLastSession;
			if (Settings.RememberLastSession)
			{
				// todo
			}
		}
		#endregion

		private void UpdateUIAfterLibraryLoad()
		{
			_loadSymbolsItem.Enabled = true;
			_unloadSymbolsItem.Enabled = true;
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
