using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;

namespace NDS_Watcher.Layout
{
	internal class WatchListContainer : InputRoll, IContainer
	{
		private List<ContainerAction> _menuActions = new();
		public IReadOnlyList<ContainerAction> MenuActions => _menuActions;

		private IContainer _parent;
		IContainer? IContainer.Parent => _parent;

		public Control TopControl => this;

		public IWatch? Watch => null;

		private Func<DepsForLoad> _getDeps;
		private List<IWatch> _watches = new();

		public WatchListContainer(IContainer parent, Func<DepsForLoad> getDeps) : base()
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

			_getDeps = getDeps;
			_parent = parent;

			QueryItemText += QueryText;
		}

		private void AddWatch()
		{
			DepsForLoad deps = _getDeps();
			NW_WatchEditor editor = new(
				deps.typeLibrary,
				deps.symbols,
				new NW_Watch("", deps.symbols));
			if (editor.ShowDialog() == DialogResult.OK)
			{
				_watches.Add(editor.Watch);
				UpdateWatches(deps.memory);
			}
		}

		public IContainer Clone(IContainer newParent)
		{
			WatchListContainer newContainer = new(newParent, _getDeps);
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
			UpdateWatches(_getDeps().memory);
		}

		private void DeleteWatch()
		{
			foreach (int i in SelectedRows)
				_watches.RemoveAt(i);
			UpdateWatches(_getDeps().memory);
		}

		private void EditWatch()
		{
			int? index = SelectionStartIndex;
			if (index.HasValue)
			{
				DepsForLoad deps = _getDeps();
				NW_WatchEditor editor = new(
					deps.typeLibrary,
					deps.symbols,
					_watches[index.Value]);
				if (editor.ShowDialog() == DialogResult.OK)
					UpdateWatches(deps.memory);
			}
		}

		public void Save(BinaryWriter stream)
		{
			throw new NotImplementedException();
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

		private void QueryText(int index, RollColumn column, out string text, ref int offsetX, ref int offsetY)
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
