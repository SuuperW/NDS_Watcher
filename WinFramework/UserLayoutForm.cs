using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Forms;

using BizHawk.Client.Common;

using NDS_Watcher.WinFramework;

namespace NDS_Watcher.Layout
{
	internal partial class UserLayoutForm : Form, IContainer
	{
		private NDS_WatcherForm _parent;

		private List<IContainer> _topLevelWatchContainers = new();
		private IContainer? _rightClickedContainer;

		private string? filename;

		private JsonSerializerOptions jsonOptions = new()
		{
			AllowTrailingCommas = true,
			IndentCharacter = '\t',
			IndentSize = 1,
			WriteIndented = true,
		};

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
			ToolStripMenuItem newWatchListItem = new("New &List");
			watchesMenu.DropDownItems.Add(newWatchListItem);
			newWatchListItem.Click += NewList_Click;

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
			watchesMenu.DropDownOpened += (_,_) => ClearRightClickContainer();

			this.ContextMenu = _formRightClickMenu;

			ResumeLayout();
		}

		private void ClearRightClickContainer() => _rightClickedContainer = null;

		public IContainer Clone(IContainer newParent)
		{
			// ??? Not sure if this is a thing that'll ever get used.
			UserLayoutForm form = new(_parent);
			JsonObject json = ToJson();
			form.LoadLayout(json);

			return form;
		}

		private void ContainerCreatedManually(IContainer container)
		{
			AddChild(container);
			BeginDrag(container);
			UpdateWatches(_parent.memoryApi);
			if (container.TopControl.Top == 0)
				container.TopControl.Location = new(20, 20);
			container.TopControl.BringToFront();
		}

		private string GetWatchAddress(IWatch watch)
		{
			return watch.LastRead.error == null ? watch.LastRead.address.ToString("X8") : "null";
		}

		public static IContainer LoadContainer(JsonObject json, IContainer parent, WatchDependencys deps)
		{
			int containerType = json.GetInt("container_type");
			IContainer? container = null;
			if (containerType == BasicWatchContainer.CONTAINER_TYPE)
				container = BasicWatchContainer.Load(json, parent, deps);
			else if (containerType == WatchGroupContainer.CONTAINER_TYPE)
				container = WatchGroupContainer.Load(json, parent, deps);
			else if (containerType == WatchListContainer.CONTAINER_TYPE)
				container = WatchListContainer.Load(json, parent, deps);

			if (container == null)
				throw new InvalidDataException("Unknown container type");
			
			return container;
		}

		private void LoadLayout(string path)
		{
			string jsonStr = File.ReadAllText(path);
			JsonObject json = JsonNode.Parse(jsonStr)?.AsObject() ?? throw new Exception("Invalid json");
			LoadLayout(json);

			_parent.Settings.RecentUserLayouts.Add(path);
			filename = path;
		}

		private void LoadLayout(JsonObject json)
		{
			if (json.GetInt("container_type") != CONTAINER_TYPE) throw new InvalidDataException("Incorrect container type.");
			int version = json.GetInt("version", 3);

			while (_topLevelWatchContainers.Count > 0)
				RemoveChild(_topLevelWatchContainers[_topLevelWatchContainers.Count - 1]);

			ClientSize = new(json.GetInt("width", ClientSize.Width), json.GetInt("height", ClientSize.Height));
			JsonArray jChildren = json.GetArray("children");
			for (int i = 0; i < jChildren.Count; i++)
			{
				IContainer child = LoadContainer(jChildren[i]!.EnsureObject(), this, _parent.Deps);
				AddChild(child);
			}
		}

		private void Save(string path)
		{
			JsonObject json = ToJson();
			File.WriteAllText(path, json.ToJsonString(jsonOptions));

			filename = path;
			_parent.Settings.RecentUserLayouts.Add(path);
		}

		private IContainer GetContainerParent()
		{
			IContainer parent = this;
			if (_rightClickedContainer is WatchGroupContainer groupContainer)
				parent = groupContainer;
			return parent;
		}

		private void EditWatch(IWatch watch)
		{
			NW_WatchEditor editor = new(_parent.Deps, watch);
			if (editor.ShowDialog() == DialogResult.OK)
				UpdateWatches(_parent.Deps.memory);
		}

		private IContainer? _draggedContainer;
		private Point _lastMouse;
		private Action<Point>? _mouseMoveAction;
		/// <summary>
		/// Mouse position isn't tracked while mousing over the context menu.
		/// So skip the first move after closing, to avoid weird jumps.
		/// </summary>
		private bool _firstMove;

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

			if (draggedControl.Top < _mainToolStrip.Bottom) draggedControl.Top = _mainToolStrip.Bottom;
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
