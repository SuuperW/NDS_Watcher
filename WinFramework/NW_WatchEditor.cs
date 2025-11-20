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

		public List<NWWatch> Watches { get; } = new List<NWWatch>();

		public Point InitialLocation { get; set;  } = new Point(0, 0);

		private readonly PathTextBox PathBox;

		private readonly TextBox NotesBox;

		public NW_WatchEditor(MultiTypeLibrary library, IEnumerable<NWWatch>? watches = null, Mode mode = Mode.New) : base()
		{
			SuspendLayout();

			ClientSize = new(320, 180);
			TableLayoutPanel tlpMain = new()
			{
				ColumnStyles = { new(), new() },
				Location = new(this.Padding.Left, this.Padding.Top),
				RowStyles = { new(), new(), new() },
				Size = new(this.ClientSize.Width - this.Padding.Horizontal - 6, 100),
				Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
			};
			int row = 0;

			// AnchorStyle.Left makes it centered in the row
			Label label1 = new() { Anchor = AnchorStyles.Left, Text = "Path:", AutoSize = true };
			PathBox = new(library)
			{
				Size = new(220, 20),
				Anchor = AnchorStyles.Left | AnchorStyles.Right
			};
			tlpMain.Controls.Add(label1, row: row, column: 0);
			tlpMain.Controls.Add(PathBox, row: row, column: 1);
			row++;

			Label label2 = new() { Anchor = AnchorStyles.Left, Text = "Notes:", AutoSize = true };
			NotesBox = new() {
				MaxLength = 256,
				Size = new(220, 20),
				Anchor = AnchorStyles.Left | AnchorStyles.Right
			};
			tlpMain.Controls.Add(label2, row: row, column: 0);
			tlpMain.Controls.Add(NotesBox, row: row, column: 1);
			row++;

			// Add an invisible control to an extra bottom row, to make the size of the real bottom row be nice.
			tlpMain.Controls.Add(new Label() { Text = "", AutoSize = true }, row: row, column: 0);

			Button OK = new()
			{
				Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
				Location = new(12, this.ClientSize.Height - this.Padding.Bottom - 3),
				Size = new(75, 23),
				Text = "OK",
				UseVisualStyleBackColor = true,
			};
			OK.Click += Ok_Click;
			Button Cancel = new()
			{
				Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
				DialogResult = DialogResult.Cancel,
				Location = new(123, this.ClientSize.Height - this.Padding.Bottom - 3),
				Size = new(75, 23),
				Text = "Cancel",
				UseVisualStyleBackColor = true,
			};
			Cancel.Click += Cancel_Click;
			AcceptButton = OK;
			AutoScaleDimensions = new(6F, 13F);
			AutoScaleMode = AutoScaleMode.Font;
			CancelButton = Cancel;
			Controls.Add(tlpMain);
			Controls.Add(OK);
			Controls.Add(Cancel);
			MaximizeBox = false;
			MinimizeBox = false;
			Name = nameof(WatchEditor);
			StartPosition = FormStartPosition.CenterParent;
			Text = "New Watch";
			Load += NWWatchNewWatch_Load;

			ResumeLayout(performLayout: false);
			PerformLayout();

			if (watches != null)
				Watches.AddRange(watches);

			_mode = mode;

			SetTitle();
		}

		private void NWWatchNewWatch_Load(object sender, EventArgs e)
		{
			if (InitialLocation.X > 0 || InitialLocation.Y > 0)
			{
				Location = InitialLocation;
			}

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
