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

		private ContextMenu _formRightClickMenu;

		private List<IContainer> _topLevelWatchContainers = new();
		private IContainer? _rightClickedContainer;

		private string? filename;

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
			ToolStripMenuItem newWatchItem = new("&New Watch...");
			watchesMenu.DropDownItems.Add(newWatchItem);
			newWatchItem.Click += NewWatchItem_Click;
			ToolStripMenuItem newAllocWatchItem = new("New &Allocation Watch...");
			//watchesMenu.DropDownItems.Add(newAllocWatchItem);
			newAllocWatchItem.Click += NewAllocWatchItem_Click;
			ToolStripMenuItem newWatchGroupItem = new("New &Group...");
			watchesMenu.DropDownItems.Add(newWatchGroupItem);
			newWatchGroupItem.Click += NewGroup_Click;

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

			MenuItem resizeItem = new("Re&size");
			_rightClickMenu.MenuItems.Add(resizeItem);
			resizeItem.Click += ResizeItem_Click;
			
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

			MenuItem _groupNewBasicWatchItem = newBasicWatchItem_rc.CloneMenu();
			MenuItem _groupNewGroupWatchItem = newWatchGroupItem_rc.CloneMenu();
			_rightClickMenu.MenuItems.Add(_groupNewBasicWatchItem);
			_rightClickMenu.MenuItems.Add(_groupNewGroupWatchItem);

			_rightClickMenu.Popup += (s, e) =>
			{
				resizeItem.Visible
					= _groupNewBasicWatchItem.Visible
					= _groupNewGroupWatchItem.Visible
					= _rightClickedContainer is WatchGroupContainer;
			};
			_formRightClickMenu.Popup += (_,_) => ClearRightClickContainer();
			watchesMenu.DropDownOpened += (_,_) => ClearRightClickContainer();

			this.ContextMenu = _formRightClickMenu;

			ResumeLayout();
		}

		private void ClearRightClickContainer() => _rightClickedContainer = null;

		public IContainer Clone()
		{
			// ??? Not sure if this is a thing that'll ever get used.
			UserLayoutForm form = new(_parent);
			MemoryStream ms = new();
			BinaryWriter writeStream = new(ms);
			this.Save(writeStream);
			ms.Seek(0, SeekOrigin.Begin);
			BinaryReader readStream = new(ms);
			form.LoadLayout(readStream);

			return form;
		}

		private void _rightClickMenu_Popup(object sender, EventArgs e)
		{
			if (_rightClickedContainer?.Watch is IWatch watch)
			{
				_rcAddressItem.Text = $"Copy &Address: {watch.LastRead.address:X8}";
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
				Clipboard.SetText(watch.LastRead.error == null ? watch.LastRead.address.ToString("X8") : "null");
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

		private void DuplicateGroup_Click(object sender, EventArgs e)
		{
			if (_rightClickedContainer is WatchGroupContainer gc)
			{
				WatchGroupContainer newContainer = gc.Clone();
				AddChild(newContainer, true);
				UpdateWatches(_parent.memoryApi);
				BeginDrag(newContainer);
			}
		}

		public static IContainer LoadContainer(BinaryReader stream, IContainer parent, DepsForLoad deps)
		{
			int containerType = stream.ReadInt32();
			IContainer? container = null;
			if (containerType == BasicWatchContainer.CONTAINER_TYPE)
				container = BasicWatchContainer.Load(stream, parent, deps);
			else if (containerType == WatchGroupContainer.CONTAINER_TYPE)
				container = WatchGroupContainer.Load(stream, parent, deps);

			if (container == null)
				throw new InvalidDataException("Unknown watch type");
			
			return container;
		}

		private void LoadLayout(string path)
		{
			using FileStream fs = File.OpenRead(path);
			using BinaryReader stream = new(fs);
			LoadLayout(stream);
			_parent.Settings.RecentUserLayouts.Add(path);
			filename = path;
		}

		private void LoadLayout(BinaryReader stream)
		{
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
				IContainer container = LoadContainer(stream, this, new() { symbols = _parent.symbols, typeLibrary = _parent.typeLibrary });
				AddChild(container, true);
			}

			UpdateWatches(_parent.memoryApi);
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

		private IContainer GetContainerParent()
		{
			IContainer parent = this;
			if (_rightClickedContainer is WatchGroupContainer groupContainer)
				parent = groupContainer;
			return parent;
		}

		private BasicWatchContainer MakeLabel(NW_Watch watch, IContainer parent)
		{
			BasicWatchContainer label = new(watch, parent) { Text = "UNREAD" };
			label.Location = new(10, 30);

			AddChild(label, parent);

			return label;
		}

		private void NewWatchItem_Click(object sender, EventArgs e)
		{
			IContainer cparent = GetContainerParent();
			NW_WatchEditor editor = new(
				_parent.typeLibrary,
				_parent.symbols,
				new NW_Watch("", _parent.symbols, cparent.Watch));
			if (editor.ShowDialog() == DialogResult.OK)
			{
				BasicWatchContainer label = MakeLabel((NW_Watch)editor.Watch, cparent);
				BeginDrag(label);

				UpdateWatches(_parent.memoryApi);
			}
		}

		private void NewGroup_Click(object sender, EventArgs e)
		{
			IContainer parent = GetContainerParent();
			NW_WatchEditor editor = new(
				_parent.typeLibrary,
				_parent.symbols,
				new TypeOverrideWatch(parent.Watch, _parent.symbols));
			if (editor.ShowDialog() == DialogResult.OK)
			{
				WatchGroupContainer newGroup = new(parent, editor.Watch);
				AddChild(newGroup, parent);
				BeginDrag(newGroup);

				UpdateWatches(_parent.memoryApi);
			}
		}

		private void EditWatch(IWatch watch)
		{
			NW_WatchEditor editor = new(_parent.typeLibrary, _parent.symbols, watch);
			if (editor.ShowDialog() == DialogResult.OK)
				UpdateWatches(_parent.memoryApi);
		}

		private void Container_DoubleClick(object sender, EventArgs e)
		{
			IContainer container = (IContainer)sender;
			EditWatch(container.Watch!);
		}

		private IContainer? _draggedContainer;
		private Point _lastMouse;
		private Action<Point>? _mouseMoveAction;
		/// <summary>
		/// Mouse position isn't tracked while mousing over the context menu.
		/// So skip the first move after closing, to avoid weird jumps.
		/// </summary>
		private bool _firstMove;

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

		private void DoDrag(Point newPosition)
		{
			if (_draggedContainer == null) return;
			if (_firstMove)
			{
				_firstMove = false;
				return;
			}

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
			_mouseMoveAction = DoDrag;
			_firstMove = true;
			
			Cursor = Cursors.SizeAll;
		}
		private void EndMosueMoveAction()
		{
			_draggedContainer = null;
			_mouseMoveAction = null;
			Cursor = Cursors.Default;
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

		private void BeginResize(IContainer container)
		{
			Control control = container.TopControl;
			Cursor.Position = control.PointToScreen(new(control.Width, control.Height));
			_draggedContainer = container;
			_mouseMoveAction = DoResize;
			_firstMove = true;

			Cursor = Cursors.SizeAll;
		}
		private void DoResize(Point newPosition)
		{
			if (_draggedContainer == null) return;
			if (_firstMove)
			{
				_firstMove = false;
				return;
			}

			Control draggedControl = _draggedContainer.TopControl;
			if (draggedControl.Left < newPosition.X)
				draggedControl.Width = newPosition.X - draggedControl.Left;
			if (draggedControl.Top < newPosition.Y)
				draggedControl.Height = newPosition.Y - draggedControl.Top;
		}
	}
}
