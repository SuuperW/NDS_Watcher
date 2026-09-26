using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;
using BizHawk.Emulation.Common;

namespace NDS_Watcher
{
	internal class DebugForm : Form
	{
		private HexTextBox _addressBox;
		private CheckBox _readBox;
		private CheckBox _writeBox;
		private CheckBox _executeBox;
		private Button _createButton;

		private InputRoll _breakpointListBox;
		private ContextMenuStrip _breakpointRightClickMenu;
		
		private InputRoll _captureListBox;
		private ContextMenuStrip _captureRightClickMenu;
		private List<StateCapture> _capturesToDisplay = new List<StateCapture>();

		private List<Breakpoint> _breakpoints = new();

		public required IDebuggable core;
		public required IMemoryApi memory;

		private const string COL_ACTIVE = "active";
		private const string COL_ADDRESS = "address";
		private const string COL_KIND = "kind";

		private const string COL_FRAME = "frame";
		private const string COL_CYCLES = "cycles";

		public DebugForm()
		{
			this.Size = new(480, 240);
			this.Text = "Debug";

			_addressBox = new()
			{
				Location = new(4, 4),
			};
			_addressBox.SetHexProperties((long)uint.MaxValue + 1);
			Controls.Add(_addressBox);

			_readBox = new()
			{
				Text = "Read",
				Location = new(4, 26),
			};
			Controls.Add(_readBox);

			_writeBox = new()
			{
				Text = "Write",
				Location = new(4, 46),
			};
			Controls.Add(_writeBox);

			_executeBox = new()
			{
				Text = "Execute",
				Location = new(4, 66),
			};
			Controls.Add(_executeBox);

			_createButton = new()
			{
				Text = "Create",
				Location = new(4, 90),
			};
			_createButton.Click += _createButton_Click;
			Controls.Add(_createButton);

			// list of breakpoints
			_breakpointRightClickMenu = new();
			_breakpointRightClickMenu.Items.Add("Delete", null, (_, _) => DeleteSelectedBreakpoint());
			_breakpointListBox = new()
			{
				Location = new(113, 5),
				Size = new(142, 190),
				ContextMenuStrip = _breakpointRightClickMenu,
				Font = _readBox.Font,
				Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,
				BackColor = Color.White,
				GridLines = false,
				FullRowSelect = true,
				AllowColumnResize = true,
			};
			_breakpointListBox.QueryRowBkColor += (InputRoll _, int _, ref Color output) => output = Color.White;
			_breakpointListBox.AllColumns.Add(new(COL_ACTIVE, 25, ""));
			_breakpointListBox.AllColumns.Add(new(COL_ADDRESS, 66, "address"));
			_breakpointListBox.AllColumns.Add(new(COL_KIND, 50, "kind"));
			_breakpointListBox.Click += _breakpointListBox_Click;
			_breakpointListBox.QueryItemText += _breakpointListBox_QueryItemText;
			_breakpointListBox.SelectedIndexChanged += _breakpointListBox_SelectedIndexChanged;
			Controls.Add(_breakpointListBox);

			// a way to view + save captured states
			_captureRightClickMenu = new();
			_captureRightClickMenu.Items.Add("Save", null, SaveSelectedCapture);
			_captureListBox = new()
			{
				Location = new(_breakpointListBox.Right + 3, 5),
				Size = new(150, 190),
				ContextMenuStrip = _captureRightClickMenu,
				Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
				Font = _readBox.Font,
				BackColor = Color.White,
				GridLines = false,
				FullRowSelect = true,
				AllowColumnResize = true,
			};
			_captureListBox.Width = this.ClientSize.Width - this.Padding.Right - _captureListBox.Left;
			_captureListBox.QueryRowBkColor += (InputRoll _, int _, ref Color output) => output = Color.White;
			_captureListBox.AllColumns.Add(new(COL_KIND, 50, "kind"));
			_captureListBox.AllColumns.Add(new(COL_ADDRESS, 66, "address"));
			_captureListBox.AllColumns.Add(new(COL_FRAME, 60, "frame"));
			_captureListBox.AllColumns.Add(new(COL_CYCLES, 90, "cpu cycles"));
			_captureListBox.QueryItemText += _captureListBox_QueryItemText;
			_captureListBox.SelectedIndexChanged += _captureListBox_SelectedIndexChanged;
			Controls.Add(_captureListBox);
		}

		private void _captureListBox_QueryItemText(InputRoll sender, int index, RollColumn column, out string text, ref int offsetX, ref int offsetY)
		{
			if (index >= _capturesToDisplay.Count)
			{
				text = "";
				return;
			}

			StateCapture capture = _capturesToDisplay[index];
			text = column.Name switch
			{
				COL_ADDRESS => capture.breakpointAddress.ToString("X8"),
				COL_KIND => capture.breakpointType.ToString(),
				COL_FRAME => capture.frame.ToString(),
				COL_CYCLES => capture.cpuCycles.ToString(),
				_ => "",
			};
		}

		private void _breakpointListBox_QueryItemText(InputRoll sender, int index, RollColumn column, out string text, ref int offsetX, ref int offsetY)
		{
			if (index >= _breakpoints.Count)
			{
				text = "";
				return;
			}

			text = column.Name switch
			{
				COL_ACTIVE => _breakpoints[index].Active ? "✔" : "",
				COL_ADDRESS => _breakpoints[index].Address.ToString("X8"),
				COL_KIND => _breakpoints[index].KindString(),
				_ => "",
			};
		}

		private void _captureListBox_SelectedIndexChanged(object sender, EventArgs e)
		{
			// nothing for now
		}

		private void SaveSelectedCapture(object sender, EventArgs e)
		{
			if (!_captureListBox.AnyRowsSelected) return;
			StateCapture capture = _capturesToDisplay[_captureListBox.FirstSelectedRowIndex];
			capture.SaveAs("capture.txt");
		}

		private void _breakpointListBox_SelectedIndexChanged(object sender, EventArgs e)
		{
			UpdateCaptureList();

			if (!_breakpointListBox.AnyRowsSelected) return;
			Breakpoint bp = _breakpoints[_breakpointListBox.FirstSelectedRowIndex];

			_addressBox.Text = bp.Address.ToString("X8");
			_readBox.Checked = (bp.Kind & Breakpoint.KIND_READ) != 0;
			_writeBox.Checked = (bp.Kind & Breakpoint.KIND_WRITE) != 0;
			_executeBox.Checked = (bp.Kind & Breakpoint.KIND_EXECUTE) != 0;
		}

		public void UpdateCaptureList()
		{
			_capturesToDisplay = _breakpointListBox.SelectedRows
				.Select(i => _breakpoints[i])
				.SelectMany(b => b.captures)
				.OrderBy(c => c.cpuCycles)
				.ToList();

			_captureListBox.RowCount = _capturesToDisplay.Count;
		}

		private void _breakpointListBox_Click(object sender, EventArgs e)
		{
			Cell? cell = _breakpointListBox.CurrentCell;
			if (cell == null || cell.RowIndex == null || cell.RowIndex < 0 || cell.RowIndex >= _breakpoints.Count) return;
			if (cell.Column == null) return;

			if (cell.Column.Name == COL_ACTIVE)
			{
				Breakpoint bp = _breakpoints[cell.RowIndex.Value];
				if (bp.Active) bp.Deactivate();
				else bp.Activate();
				_breakpointListBox.InvalidateRow(cell.RowIndex.Value);
			}
		}

		private void _createButton_Click(object sender, EventArgs e)
		{
			int? raw = _addressBox.ToRawInt();
			if (raw == null)
			{
				MessageBox.Show("Invalid address.");
				return;
			}

			Breakpoint bp = new()
			{
				core = core,
				memory = memory,
				Address = (uint)raw,
			};
			if (_readBox.Checked) bp.Kind |= Breakpoint.KIND_READ;
			if (_writeBox.Checked) bp.Kind |= Breakpoint.KIND_WRITE;
			if (_executeBox.Checked) bp.Kind |= Breakpoint.KIND_EXECUTE;
			bp.Activate();

			_breakpoints.Add(bp);
			_breakpointListBox.RowCount = _breakpoints.Count;
		}

		private void DeleteSelectedBreakpoint()
		{
			if (!_breakpointListBox.AnyRowsSelected) return;
			foreach (int index in _breakpointListBox.SelectedRows.Reverse())
				_breakpoints.RemoveAt(index);
			_breakpointListBox.DeselectAll();
		}
	}
}
