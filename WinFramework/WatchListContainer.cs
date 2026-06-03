using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;

namespace NDS_Watcher.Layout
{
	internal class WatchListContainer : InputRoll, IContainer
	{
		public const int CONTAINER_TYPE = 3;

		private List<ContainerAction> _menuActions = new();
		public IReadOnlyList<ContainerAction> MenuActions => _menuActions;

		private IContainer _parent;
		IContainer? IContainer.Parent => _parent;

		public Control TopControl => this;

		public IWatch? Watch => null;

		private WatchDependencys _deps;
		private List<IWatch> _watches = new();

		public WatchListContainer(IContainer parent, WatchDependencys deps) : base()
		{
			AllColumns.Add(new("Notes", 60, "Notes"));
			AllColumns.Add(new("Value", 100, "Value"));
			AllColumns.Add(new("Path", 140, "Path"));
			Width = AllColumns.Sum(c => c.Width) - 1; // minus 1 because the scrollbar code has a mysterious +1
			Height = 200;
			FullRowSelect = true;
			AllowColumnReorder = true;
			AllowColumnResize = true;

			_menuActions.Add(new("Add Watch", AddWatch));
			_menuActions.Add(new("Copy Watch", CloneWatch));
			_menuActions.Add(new("Delete Watch", DeleteWatch));
			_menuActions.Add(new("Edit Watch", EditWatch));

			_deps = deps;
			_parent = parent;

			QueryItemText += QueryText;
		}

		private void AddWatch()
		{
			NW_WatchEditor editor = new(_deps, new NW_Watch("", _deps.symbols));
			if (editor.ShowDialog() == DialogResult.OK)
			{
				_watches.Add(editor.Watch);
				UpdateWatches(_deps.Memory);
			}
		}

		public IContainer Clone(IContainer newParent)
		{
			WatchListContainer newContainer = new(newParent, _deps);
			for (int i = 0; i < _watches.Count; i++)
				newContainer._watches.Add(_watches[i].Clone());
			return newContainer;
		}

		private void CloneWatch()
		{
			if (!AnyRowsSelected) return;

			int index = SelectionEndIndex!.Value;
			foreach (int i in SelectedRows)
			{
				_watches.Insert(index, _watches[i].Clone());
				index++;
			}
			UpdateWatches(_deps.Memory);
		}

		private void DeleteWatch()
		{
			foreach (int i in SelectedRows)
				_watches.RemoveAt(i);
			UpdateWatches(_deps.Memory);
		}

		private void EditWatch()
		{
			int? index = SelectionStartIndex;
			if (index.HasValue)
			{
				NW_WatchEditor editor = new(_deps, _watches[index.Value]);
				if (editor.ShowDialog() == DialogResult.OK)
					UpdateWatches(_deps.Memory);
			}
		}

		public static WatchListContainer Load(JsonObject json, IContainer parent, WatchDependencys deps)
		{
			if (json.GetInt("container_type") != CONTAINER_TYPE) throw new InvalidDataException("Incorrect container type.");
			int version = json.GetInt("version", 1);

			WatchListContainer container = new(parent, deps);
			container.Left = json.GetInt("x", 0);
			container.Top = json.GetInt("y", 0);
			container.Width = json.GetInt("width", container.Width);
			container.Height = json.GetInt("height", container.Height);

			JsonArray jChildren = json.GetArray("children");
			for (int i = 0; i < jChildren.Count; i++)
			{
				IWatch child = WatchLoader.Load(jChildren[i]!.EnsureObject(), null, deps);
				container._watches.Add(child);
			}

			return container;
		}

		public JsonObject ToJson()
		{
			JsonObject j = new();
			j["container_type"] = CONTAINER_TYPE;
			j["version"] = 1;
			j["x"] = Left;
			j["y"] = Top;
			j["width"] = Width;
			j["height"] = Height;

			JsonArray jWatches = new();
			foreach (IWatch watch in _watches)
				jWatches.Add(watch.ToJson());
			j["watches"] = jWatches;

			return j;
		}

		public void UpdateWatches(IMemoryApi memory)
		{
			foreach (IWatch watch in _watches)
				watch.Update(memory);
			RowCount = _watches.Count; // Does refresh
		}

		protected override void OnDoubleClick(EventArgs e)
		{
			base.OnDoubleClick(e);
			EditWatch();
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			if (e.Modifiers == Keys.Alt)
			{
				int[] selectedRows = SelectedRows.ToArray();
				if (selectedRows.Length == 0) return;

				bool moved = false;
				if (e.KeyCode == Keys.Up)
				{
					int min = 0;
					for (int i = 0; i < selectedRows.Length; i++)
					{
						int index = selectedRows[i];
						if (index > min)
						{
							IWatch watch = _watches[index];
							_watches.RemoveAt(index);
							_watches.Insert(index - 1, watch);
							selectedRows[i] = index - 1;
							moved = true;
						}
						else
							min++;
					}
				}
				else if (e.KeyCode == Keys.Down)
				{
					int max = _watches.Count - 1;
					for (int i = selectedRows.Length - 1; i >= 0; i--)
					{
						int index = selectedRows[i];
						if (index < max)
						{
							IWatch watch = _watches[index];
							_watches.RemoveAt(index);
							_watches.Insert(index + 1, watch);
							selectedRows[i] = index + 1;
							moved = true;
						}
						else
							max--;
					}
				}

				if (moved)
				{
					SuspendLayout();
					DeselectAll();
					foreach (int index in selectedRows)
						SelectRow(index, true);
					ResumeLayout();
				}
			}
			
			base.OnKeyDown(e);
		}

		private void QueryText(InputRoll sender, int index, RollColumn column, out string text, ref int offsetX, ref int offsetY)
		{
			if (index < 0 || index >= _watches.Count)
			{
				text = "";
				return;
			}

			text = column.Name switch
			{
				"Notes" => _watches[index].Notes,
				"Value" => _watches[index].LastRead.Read(),
				"Path" => (_watches[index] is IPathedWatch pw) ? pw.Path : "",
				_ => "",
			};
		}


		void IContainer.AddChild(IContainer child) => throw new InvalidOperationException("List container cannot have children");
		private List<IContainer> _children = new();
		public IEnumerator<IContainer> GetEnumerator() => _children.GetEnumerator();
		void IContainer.RemoveChild(IContainer child) => throw new InvalidOperationException("List container cannot have children");
	}
}
