using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Common.CollectionExtensions;
using BizHawk.WinForms.Controls;
using NDS_Watcher;
using Emu = BizHawk.Emulation.Common;

namespace BizHawk.Client.EmuHawk
{
	public sealed class NW_WatchEditor : Form
	{
		public enum Mode
		{
			New,
			Duplicate,
			Edit,
		}

		private Mode _mode = Mode.New;
		private bool _loading = true;

		public List<NWWatch> Watches { get; } = new List<NWWatch>();

		public Point InitialLocation { get; set;  } = new Point(0, 0);

		private readonly PathTextBox PathBox;

		private readonly TextBox NotesBox;

		public NW_WatchEditor(IEnumerable<NWWatch>? watches = null, Mode mode = Mode.New)
		{
			SuspendLayout();

			TableLayoutPanel tlpMain = new()
			{
				ColumnStyles = { new(), new() },
				Location = new(4, 4),
				RowStyles = { new(), new(), new(), new(), new(), new() },
				Size = new(201, 160),
			};
			int row = 0;

			LocLabelEx label1 = new() { Anchor = AnchorStyles.Right, Text = "Path:" };
			PathBox = new()
			{
				Size = new(100, 20),
			};
			tlpMain.Controls.Add(label1, row: row, column: 0);
			tlpMain.Controls.Add(PathBox, row: row, column: 1);
			row++;

			LocLabelEx label2 = new() { Anchor = AnchorStyles.Right, Text = "Notes:" };
			NotesBox = new() { MaxLength = 256, Size = new(120, 20) };
			tlpMain.Controls.Add(label2, row: row, column: 0);
			tlpMain.Controls.Add(NotesBox, row: row, column: 1);
			row++;

			Button OK = new()
			{
				Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
				Location = new(12, 260),
				Size = new(75, 23),
				Text = "OK",
				UseVisualStyleBackColor = true,
			};
			OK.Click += Ok_Click;
			Button Cancel = new()
			{
				Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
				DialogResult = DialogResult.Cancel,
				Location = new(123, 260),
				Size = new(75, 23),
				Text = "Cancel",
				UseVisualStyleBackColor = true,
			};
			Cancel.Click += Cancel_Click;
			AcceptButton = OK;
			AutoScaleDimensions = new(6F, 13F);
			AutoScaleMode = AutoScaleMode.Font;
			CancelButton = Cancel;
			ClientSize = new(215, 296);
			Controls.Add(tlpMain);
			Controls.Add(OK);
			Controls.Add(Cancel);
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = false;
			MinimizeBox = false;
			Name = nameof(WatchEditor);
			StartPosition = FormStartPosition.CenterParent;
			Text = "New Watch";
			Load += RamWatchNewWatch_Load;

			ResumeLayout(performLayout: false);
			PerformLayout();

			if (watches != null)
				Watches.AddRange(watches);

			_mode = mode;

			SetTitle();
		}

		private void RamWatchNewWatch_Load(object sender, EventArgs e)
		{
			if (InitialLocation.X > 0 || InitialLocation.Y > 0)
			{
				Location = InitialLocation;
			}

			_loading = false;

			switch (_mode)
			{
				default:
				case Mode.New:
					break;
				case Mode.Duplicate:
				case Mode.Edit:
					if (Watches.Count > 1)
					{
						NotesBox.Enabled = false;
						NotesBox.Text = "";

						PathBox.Enabled = false;
						PathBox.Text = Watches.Select(a => a.path).Aggregate((p, nextStr) => $"{p},{nextStr}");
					}
					else
					{
						NotesBox.Text = Watches[0].notes;
						NotesBox.Select();
						PathBox.Text = Watches[0].path;
					}

					break;
			}
		}

		private void SetTitle()
		{
			Text = _mode switch
			{
				Mode.New => "New Watch",
				Mode.Edit => $"Edit {(Watches.Count == 1 ? "Watch" : "Watches")}",
				Mode.Duplicate => "Duplicate Watch",
				_ => "New Watch",
			};
		}

		private void Cancel_Click(object sender, EventArgs e)
		{
			DialogResult = DialogResult.Cancel;
			Close();
		}

		private void Ok_Click(object sender, EventArgs e)
		{
			DialogResult = DialogResult.OK;

			switch (_mode)
			{
				default:
				case Mode.New:
					Watches.Add(new NWWatch()
					{
						path = PathBox.Text,
						notes = NotesBox.Text
					});
					break;
				case Mode.Edit:
					DoEdit();
					break;
				case Mode.Duplicate:
					List<NWWatch> tempWatchList = new();
					tempWatchList.AddRange(Watches);
					Watches.Clear();
					foreach (NWWatch watch in tempWatchList)
					{
						Watches.Add(new()
						{
							notes = watch.notes,
							path = watch.path
						});
					}

					DoEdit();
					break;
			}

			Close();
		}

		private void DoEdit()
		{
			if (Watches.Count == 1)
			{
				Watches[0].notes = NotesBox.Text;
			}
		}
	}
}
