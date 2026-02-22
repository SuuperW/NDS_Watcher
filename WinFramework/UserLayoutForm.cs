using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using BizHawk.Client.Common;
using NDS_Watcher.WinFramework;

namespace NDS_Watcher
{
	internal class UserLayoutForm : Form
	{
		private NDS_WatcherForm _parent;
		private MenuStrip _mainToolStrip;
		private ContextMenu _rightClickMenu;
		private MenuItem _rcAddressItem;

		private List<IWatch> _watches = new();
		private List<SelectableLabel> _watchLabels = new();
		private IWatch? _rightClickedWatch;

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
			_rcAddressItem.Text = $"Copy &Address: {_rightClickedWatch!.GetAddress(_parent.memoryApi):X8}";
		}

		private void DeleteWatch_Click(object sender, EventArgs e)
		{
			if (_rightClickedWatch == null) return;
			int index = _watches.IndexOf(_rightClickedWatch);
			if (index == -1) return;

			_watches.RemoveAt(index);
			Controls.Remove(_watchLabels[index]);
			_watchLabels.RemoveAt(index);
		}
		private void EditWatch_Click(object sender, EventArgs e)
		{
			if (_rightClickedWatch == null) return;
			int index = _watches.IndexOf(_rightClickedWatch);
			if (index == -1) return;

			Label_DoubleClick(_watchLabels[index], new());
		}

		private void MoveWatch_Click(object sender, EventArgs e)
		{
			if (_rightClickedWatch == null) return;
			int index = _watches.IndexOf(_rightClickedWatch);
			if (index == -1) return;

			BeginDrag(_watchLabels[index]);
		}

		private void _rcAddressItem_Click(object sender, EventArgs e)
		{
			Clipboard.SetText(_rightClickedWatch!.GetAddress(_parent.memoryApi).ToString("X8"));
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
			BinaryReader stream = new(File.OpenRead(path));
			int version = stream.ReadByte();
			if (version != 1)
				throw new InvalidDataException();

			_watches.Clear();
			_watchLabels.Clear();
			int width = stream.ReadInt32();
			int h = stream.ReadInt32();
			ClientSize = new(width, h);
			int count = stream.ReadInt32();
			for (int i = 0; i < count; i++)
			{
				IWatch w = NW_Watch.Load(stream, _parent.typeLibrary, _parent.symbols);
				_watches.Add(w);
				SelectableLabel label = MakeLabel();
				label.Top = stream.ReadInt32();
				label.Left = stream.ReadInt32();
			}

			_parent.Settings.RecentUserLayouts.Add(path);
		}

		private void Save(string path)
		{
			BinaryWriter stream = new(File.OpenWrite(path));
			// version
			stream.Write((byte)1);

			stream.Write(ClientSize.Width);
			stream.Write(ClientSize.Height);
			stream.Write(_watches.Count);
			for (int i = 0; i < _watches.Count; i++)
			{
				_watches[i].Save(stream);
				stream.Write(_watchLabels[i].Top);
				stream.Write(_watchLabels[i].Left);
			}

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

		public void UpdateValues()
		{
			for (int i = 0; i < _watches.Count; i++)
			{
				_watchLabels[i].Text = $"{_watches[i].Notes}: {_watches[i].Read(_parent.memoryApi)}";
			}
		}

		protected override void OnClick(EventArgs e)
		{
			base.OnClick(e);
			ActiveControl = null;
		}

		private SelectableLabel MakeLabel()
		{
			SelectableLabel label = new() { Text = "UNREAD" };
			label.Tag = _watchLabels.Count;
			_watchLabels.Add(label);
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
				BeginDrag(MakeLabel());
				_watches.Add(editor.Watches[0]);

				UpdateValues();
			}
		}

		private void Label_DoubleClick(object sender, EventArgs e)
		{
			SelectableLabel label = (sender as SelectableLabel)!;
			int index = (int)label.Tag;
			if (_watches[index] is NW_Watch basicWatch)
			{
				NW_WatchEditor editor = new(_parent.typeLibrary, _parent.symbols, [ basicWatch ]);
				if (editor.ShowDialog() == DialogResult.OK)
				{
					if (editor.Watches.Count == 0)
					{
						_watches.RemoveAt(index);
						Controls.Remove(label);
						_watchLabels.RemoveAt(index);
					}

					UpdateValues();
				}
			}
		}

		private SelectableLabel? _dragLabel;
		private void Label_MouseUp(object sender, MouseEventArgs e) => EndDrag();
		private void Label_MouseDown(object sender, MouseEventArgs e)
		{
			if (ModifierKeys == Keys.Alt)
				BeginDrag((sender as SelectableLabel)!);

			else if (e.Button == MouseButtons.Right)
			{
				SelectableLabel label = (sender as SelectableLabel)!;
				int index = (int)label.Tag;
				_rightClickedWatch = _watches[index];
			}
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
			if (_dragLabel == null) return;

			Point delta = new(newPosition.X - _lastMouse.X, newPosition.Y - _lastMouse.Y);
			_dragLabel.Top += delta.Y;
			_dragLabel.Left += delta.X;

			if (_dragLabel.Top < 0) _dragLabel.Top = 0;
			if (_dragLabel.Left < 0) _dragLabel.Left = 0;
			if (_dragLabel.Bottom > ClientSize.Height) _dragLabel.Top = ClientSize.Height - _dragLabel.Height;
			if (_dragLabel.Right > ClientSize.Width) _dragLabel.Left = ClientSize.Width - _dragLabel.Width;
		}
		private void BeginDrag(SelectableLabel label)
		{
			_dragLabel = label;
			Cursor = Cursors.SizeAll;
		}
		private void EndDrag()
		{
			_dragLabel = null;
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
