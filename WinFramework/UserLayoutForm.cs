using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using BizHawk.Client.Common;
using NDS_Watcher.WinFramework;

namespace NDS_Watcher.Layout
{
	internal partial class UserLayoutForm : Form, IContainer
	{
		private NDS_WatcherForm _parent;
		private MenuStrip _mainToolStrip;
		private ContextMenu _rightClickMenu;
		private MenuItem _rcAddressItem;

		private List<IContainer> _topLevelWatchContainers = new();
		private IContainer? _rightClickedContainer;

		private string? filename;

		public IMemoryApi Memory => _parent.memoryApi;

		public UserLayoutForm(NDS_WatcherForm parent)
		{
			_parent = parent;

			SuspendLayout();

			_mainToolStrip = new();
			Controls.Add(_mainToolStrip);

			ToolStripMenuItem fileMenu = new("&File");
			_mainToolStrip.Items.Add(fileMenu);
			ToolStripMenuItem saveItem = new("&Save layout");
			fileMenu.DropDownItems.Add(saveItem);
			saveItem.Click += SaveItem_Click;
			ToolStripMenuItem saveAsItem = new("S&ave layout as...");
			fileMenu.DropDownItems.Add(saveAsItem);
			saveAsItem.Click += SaveAsItem_Click;
			ToolStripMenuItem loadItem = new("&Load layout...");
			fileMenu.DropDownItems.Add(loadItem);
			loadItem.Click += LoadItem_Click;
			RecentExt.MakeItem(parent.Settings.RecentUserLayouts, fileMenu, parent, LoadLayout);

			ToolStripMenuItem watchesMenu = new("&Watches");
			_mainToolStrip.Items.Add(watchesMenu);
			ToolStripMenuItem newWatchItem = new("&New Pathed Watch");
			watchesMenu.DropDownItems.Add(newWatchItem);
			newWatchItem.Click += NewWatchItem_Click;
			ToolStripMenuItem newAllocWatchItem = new("New &Allocation Watch");
			watchesMenu.DropDownItems.Add(newAllocWatchItem);
			newAllocWatchItem.Click += NewAllocWatchItem_Click;

			_rightClickMenu = new();
			_rightClickMenu.Popup += _rightClickMenu_Popup;
			_rcAddressItem = new("Copy &Address: x");
			_rightClickMenu.MenuItems.Add(_rcAddressItem);
			_rcAddressItem.Click += _rcAddressItem_Click;

			MenuItem deleteWatchItem = new("&Delete");
			_rightClickMenu.MenuItems.Add(deleteWatchItem);
			deleteWatchItem.Click += DeleteWatch_Click;

			MenuItem editWatchItem = new("&Edit");
			_rightClickMenu.MenuItems.Add(editWatchItem);
			editWatchItem.Click += EditWatch_Click;

			MenuItem moveWatchItem = new("&Move");
			_rightClickMenu.MenuItems.Add(moveWatchItem);
			moveWatchItem.Click += MoveWatch_Click;

			ResumeLayout();
		}

		private void _rightClickMenu_Popup(object sender, EventArgs e)
		{
			if (_rightClickedContainer is IAddressableContainer ac)
			{
				_rcAddressItem.Text = $"Copy &Address: {ac.GetAddress():X8}";
				_rcAddressItem.Visible = true;
			}
			else
			{
				_rcAddressItem.Visible = false;
			}
		}

		private void DeleteWatch_Click(object sender, EventArgs e)
		{
			if (_rightClickedContainer == null) return;
			RemoveChild(_rightClickedContainer);
		}
		private void EditWatch_Click(object sender, EventArgs e)
		{
			if (_rightClickedContainer is BasicWatchContainer bc)
				EditBasicWatch(bc);
		}

		private void MoveWatch_Click(object sender, EventArgs e)
		{
			if (_rightClickedContainer == null) return;
			BeginDrag(_rightClickedContainer);
		}

		private void _rcAddressItem_Click(object sender, EventArgs e)
		{
			if (_rightClickedContainer is IAddressableContainer ac)
				Clipboard.SetText(ac.GetAddress().ToString("X8"));
		}

		private void NewAllocWatchItem_Click(object sender, EventArgs e)
		{
			throw new NotImplementedException();
		}

		private void LoadItem_Click(object sender, EventArgs e)
		{
			string mostRecent = _parent.Settings.RecentUserLayouts.MostRecent;
			string initialPath;
			if (mostRecent.Length > 0)
				initialPath = Path.GetDirectoryName(mostRecent);
			else
				initialPath = _parent.GetInitialSymbolDirectory();

			OpenFileDialog ofd = new()
			{
				InitialDirectory = initialPath,
				Filter = "Layout files|*.nwl",
			};
			if (ofd.ShowDialog() == DialogResult.Cancel)
				return;

			LoadLayout(ofd.FileName);
		}

		private void LoadLayout(string path)
		{
			using BinaryReader stream = new(File.OpenRead(path));
			int version = stream.ReadByte();
			if (version < 2 && version > 2)
				throw new InvalidDataException();

			while (_topLevelWatchContainers.Count > 0)
				RemoveChild(_topLevelWatchContainers[_topLevelWatchContainers.Count - 1]);

			int width = stream.ReadInt32();
			int h = stream.ReadInt32();
			ClientSize = new(width, h);
			int count = stream.ReadInt32();
			for (int i = 0; i < count; i++)
			{
				int containerType = stream.ReadInt32();
				IContainer? container = null;
				if (containerType == BasicWatchContainer.CONTAINER_TYPE)
					container = BasicWatchContainer.Load(stream, this, _parent.typeLibrary, _parent.symbols);

				if (container == null)
					throw new InvalidDataException("Unknown watch type");

				_topLevelWatchContainers.Add(container);
				Controls.Add(container.TopControl);
			}

			_parent.Settings.RecentUserLayouts.Add(path);
		}

		private void Save(string path)
		{
			BinaryWriter stream = new(File.OpenWrite(path));
			Save(stream);

			filename = path;
			_parent.Settings.RecentUserLayouts.Add(path);
		}

		private void SaveAsItem_Click(object sender, EventArgs e)
		{
			string mostRecent = _parent.Settings.RecentUserLayouts.MostRecent;
			string initialPath;
			if (mostRecent.Length > 0)
				initialPath = Path.GetDirectoryName(mostRecent);
			else
				initialPath = _parent.GetInitialSymbolDirectory();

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

		protected override void OnClick(EventArgs e)
		{
			base.OnClick(e);
			ActiveControl = null;
		}

		private BasicWatchContainer MakeLabel(NW_Watch watch)
		{
			BasicWatchContainer label = new(watch, this) { Text = "UNREAD" };
			_topLevelWatchContainers.Add(label);
			Controls.Add(label);
			label.Location = new(10, 30);

			label.MouseDown += Label_MouseDown;
			label.MouseUp += Label_MouseUp;
			label.MouseMove += Label_MouseMove;
			label.DoubleClick += Label_DoubleClick;

			label.ContextMenu = _rightClickMenu;

			return label;
		}

		private void NewWatchItem_Click(object sender, EventArgs e)
		{
			NW_WatchEditor editor = new(_parent.typeLibrary, _parent.symbols, [ new NW_Watch("", _parent.symbols) ]);
			if (editor.ShowDialog() == DialogResult.OK && editor.Watches.Count == 1)
			{
				BeginDrag(MakeLabel(editor.Watches[0]));

				UpdateWatches();
			}
		}

		private void EditBasicWatch(BasicWatchContainer container)
		{
			NW_WatchEditor editor = new(_parent.typeLibrary, _parent.symbols, [ container.watch ]);
			if (editor.ShowDialog() == DialogResult.OK)
			{
				if (editor.Watches.Count == 0)
				{
					Controls.Remove(container);
					IContainer lc = container;
					if (lc.Parent != null)
						lc.Parent.RemoveChild(container);
					else
						_topLevelWatchContainers.Remove(container);
				}

				UpdateWatches();
			}

		}

		private void Label_DoubleClick(object sender, EventArgs e)
		{
			BasicWatchContainer label = (sender as BasicWatchContainer)!;
			EditBasicWatch(label);
		}

		private IContainer? _draggedContainer;
		private void Label_MouseUp(object sender, MouseEventArgs e) => EndDrag();
		private void Label_MouseDown(object sender, MouseEventArgs e)
		{
			BasicWatchContainer label = (sender as BasicWatchContainer)!;

			if (ModifierKeys == Keys.Alt)
				BeginDrag(label);
			else if (e.Button == MouseButtons.Right)
				_rightClickedContainer = label;
		}
		private void Label_MouseMove(object sender, MouseEventArgs e)
		{
			SelectableLabel c = (sender as SelectableLabel)!;
			Point x = new(e.Location.X + c.Location.X, e.Location.Y + c.Location.Y);
			DoDrag(x);
			_lastMouse = x;
		}

		Point _lastMouse;
		private void DoDrag(Point newPosition)
		{
			if (_draggedContainer == null) return;

			Point delta = new(newPosition.X - _lastMouse.X, newPosition.Y - _lastMouse.Y);
			Control draggedControl = _draggedContainer.TopControl;
			draggedControl.Top += delta.Y;
			draggedControl.Left += delta.X;

			if (draggedControl.Top < 0) draggedControl.Top = 0;
			if (draggedControl.Left < 0) draggedControl.Left = 0;
			Size clientSize = _draggedContainer.Parent!.TopControl.ClientSize;
			if (draggedControl.Bottom > clientSize.Height) draggedControl.Top = clientSize.Height - draggedControl.Height;
			if (draggedControl.Right > clientSize.Width) draggedControl.Left = clientSize.Width - draggedControl.Width;
		}
		private void BeginDrag(IContainer container)
		{
			_draggedContainer = container;
			Cursor = Cursors.SizeAll;
		}
		private void EndDrag()
		{
			_draggedContainer = null;
			Cursor = Cursors.Default;
		}
		protected override void OnMouseMove(MouseEventArgs e)
		{
			base.OnMouseMove(e);
			DoDrag(e.Location);

			_lastMouse = e.Location;
		}
		protected override void OnMouseUp(MouseEventArgs e)
		{
			base.OnMouseUp(e);
			EndDrag();
		}
	}
}
