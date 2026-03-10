using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace NDS_Watcher.Layout
{
	internal partial class UserLayoutForm
	{
		private MenuStrip _mainToolStrip;
		private ContextMenu _rightClickMenu;
		private MenuItem _rcAddressItem;
		private MenuItem _groupNewBasicWatchItem;
		private MenuItem _groupNewGroupWatchItem;
		private MenuItem _resizeItem;

		private MenuItem _rcSeparator = new("-");
		private List<MenuItem> _rcContainerItems = new();

		private ContextMenu _formRightClickMenu;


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

		private void NewWatchItem_Click(object sender, EventArgs e)
		{
			IContainer cparent = GetContainerParent();
			NW_WatchEditor editor = new(
				_parent.typeLibrary,
				_parent.symbols,
				new NW_Watch("", _parent.symbols, cparent.Watch));
			if (editor.ShowDialog() == DialogResult.OK)
			{
				BasicWatchContainer label = new((NW_Watch)editor.Watch, cparent) { Text = "UNREAD" };
				ContainerCreatedManually(label);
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
				ContainerCreatedManually(newGroup);
			}
		}

		private void NewList_Click(object sender, EventArgs e)
		{
			IContainer parent = GetContainerParent();
			WatchListContainer container = new(parent, _parent.GetDeps);
			ContainerCreatedManually(container);
		}
		#endregion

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
