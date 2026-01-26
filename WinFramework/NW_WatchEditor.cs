using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;
using BizHawk.Common.CollectionExtensions;
using BizHawk.WinForms.Controls;
using NDS_Watcher;
using Emu = BizHawk.Emulation.Common;

namespace NDS_Watcher
{
	public sealed class NW_WatchEditor : Form
	{
		public enum Mode
		{
			Duplicate,
			Edit,
		}

		private Mode _mode = Mode.Edit;

		public List<NW_Watch> Watches { get; } = new List<NW_Watch>();

		public Point InitialLocation { get; set;  } = new Point(0, 0);

		private readonly PathTextBox PathBox;
		private readonly TextBox NotesBox;
		private readonly HexTextBox AddressBox;
		private readonly TextBox TypeBox;

		private MultiTypeLibrary _library;
		private SymbolSet _symbols;

		private Field? _field;
		private Field? Field
		{
			get => _field;
			set
			{
				_field = value;
				PathBox.SetField(value);
			}
		}
		private FieldType? _type;
		private int? _offset;

		public NW_WatchEditor(MultiTypeLibrary library, SymbolSet symbols, IEnumerable<NW_Watch> watches, Mode mode = Mode.Edit) : base()
		{
			SuspendLayout();

			_library = library;
			_symbols = symbols;
			Watches.AddRange(watches);

			ClientSize = new(320, 150);
			TableLayoutPanel tlpMain = new()
			{
				ColumnStyles = { new(), new() },
				Location = new(this.Padding.Left, this.Padding.Top),
				RowStyles = { new(), new(), new(), new(), new() },
				Size = new(
					this.ClientSize.Width - this.Padding.Horizontal - 6,
					this.ClientSize.Height - this.Padding.Bottom - 30),
				Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
			};
			Controls.Add(tlpMain);
			int row = 0;

			// AnchorStyle.Left makes it centered in the row
			Label label1 = new() { Anchor = AnchorStyles.Left, Text = "Path:", AutoSize = true };
			PathBox = new(symbols)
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

			Label label3 = new()  { Anchor = AnchorStyles.Left, Text = "Address:", AutoSize = true };
			AddressBox = new() {
				MaxLength = 8,
				Nullable = true,
				Size = new(220, 20),
				Anchor = AnchorStyles.Left | AnchorStyles.Right
			};
			tlpMain.Controls.Add(label3, row: row, column: 0);
			tlpMain.Controls.Add(AddressBox, row: row, column: 1);
			row++;

			Label label4 = new()  { Anchor = AnchorStyles.Left, Text = "Type:", AutoSize = true };
			TypeBox = new() {
				MaxLength = 256,
				Size = new(220, 20),
				Anchor = AnchorStyles.Left | AnchorStyles.Right
			};
			tlpMain.Controls.Add(label4, row: row, column: 0);
			tlpMain.Controls.Add(TypeBox, row: row, column: 1);
			row++;

			// Add an invisible control to an extra bottom row, to make the size of the real bottom row be nice.
			tlpMain.Controls.Add(new Label() { Text = "", AutoSize = true }, row: row, column: 0);

			Button OK = new()
			{
				Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
				Size = new(75, 23),
				Text = "OK",
				UseVisualStyleBackColor = true,
			};
			OK.Location = new(12, ClientSize.Height - Padding.Bottom - OK.Margin.Bottom - OK.Height);
			OK.Click += Ok_Click;
			Controls.Add(OK);

			//Button deleteBtn = new()
			//{
			//	Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
			//	Size = new(75, 23),
			//	Text = "Delete",
			//	UseVisualStyleBackColor = true,
			//};
			//deleteBtn.Location = new(OK.Right + Math.Max(OK.Margin.Right, deleteBtn.Margin.Left), ClientSize.Height - Padding.Bottom - deleteBtn.Margin.Bottom - deleteBtn.Height);
			//deleteBtn.Click += DeleteBtn_Click;
			//Controls.Add(deleteBtn);

			Button Cancel = new()
			{
				Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
				DialogResult = DialogResult.Cancel,
				Size = new(75, 23),
				Text = "Cancel",
				UseVisualStyleBackColor = true,
			};
			Cancel.Location = new(123, ClientSize.Height - Padding.Bottom - OK.Margin.Bottom - OK.Height);
			Cancel.Click += Cancel_Click;
			Controls.Add(Cancel);

			AcceptButton = OK;
			AutoScaleDimensions = new(6F, 13F);
			AutoScaleMode = AutoScaleMode.Font;
			CancelButton = Cancel;
			MaximizeBox = false;
			MinimizeBox = false;
			Name = nameof(NW_WatchEditor);
			StartPosition = FormStartPosition.CenterParent;
			Text = "New Watch";
			Load += NWWatchNewWatch_Load;

			ResumeLayout(performLayout: false);
			PerformLayout();

			_mode = mode;

			SetTitle();
		}

		private void DeleteBtn_Click(object sender, EventArgs e)
		{
			DialogResult = DialogResult.OK;
			Watches.Clear();
			Close();
		}

		private void NWWatchNewWatch_Load(object sender, EventArgs e)
		{
			if (InitialLocation.X > 0 || InitialLocation.Y > 0)
			{
				Location = InitialLocation;
			}

			if (Watches.Count > 1)
			{
				NotesBox.Enabled = false;
				NotesBox.Text = "";

				PathBox.Enabled = false;
				PathBox.Text = Watches.Select(a => a.path).Aggregate((p, nextStr) => $"{p},{nextStr}");
			}
			else
			{
				NotesBox.Text = Watches[0].Notes;
				NotesBox.Select();
				PathBox.Text = Watches[0].path;
			}

			if (Watches.Select(static w => w.globalBase?.offset).Distinct().CountIsAtLeast(2))
			{
				AddressBox.Enabled = false;
				AddressBox.Text = "";
			}
			else
			{
				AddressBox.Text = Watches[0].globalBase == null ? "" : Watches[0].globalBase!.offset.ToString("X");
			}

			if (Watches.Select(static w => w.globalBase?.type).Distinct().CountIsAtLeast(2))
			{
				TypeBox.Enabled = false;
				TypeBox.Text = "";
			}
			else
			{
				TypeBox.Text = Watches[0].globalBase == null ? "" : Watches[0].globalBase!.type.Name;
			}

			if (TypeBox.Enabled)
			{
				TypeBox.AutoCompleteMode = AutoCompleteMode.Suggest;
				TypeBox.AutoCompleteSource = AutoCompleteSource.CustomSource;
				TypeBox.AutoCompleteCustomSource.AddRange(_library.EnumerateTypeNames().ToArray());

				TypeBox.TextChanged += (s, e) =>
				{
					if (TypeBox.AutoCompleteCustomSource.Contains(TypeBox.Text))
					{
						TypeBox.BackColor = AddressBox.BackColor;
						_type = _library.GetType(TypeBox.Text)!;
						if (_offset != null)
						{
							Field = new Field()
							{
								name = "base",
								offset = _offset.Value,
								type = _type,
							};
						}
					}
					else
					{
						_type = null;
						Field = null;
					}
				};
				TypeBox.Leave += (s, e) =>
				{
					if (!TypeBox.AutoCompleteCustomSource.Contains(TypeBox.Text) && !string.IsNullOrEmpty(TypeBox.Text))
						TypeBox.BackColor = Color.Red;
				};

			}

			AddressBox.TextChanged += (s, e) =>
			{
				_offset = AddressBox.ToRawInt();
				if (_offset != null && _type != null)
				{
					Field = new Field()
					{
						name = "base",
						offset = _offset.Value,
						type = _type,
					};
				}
				else
				{
					Field = null;
				}
			};

			_offset = AddressBox.ToRawInt();
			_type = _library.GetType(TypeBox.Text);
			if (_offset != null && _type != null)
			{
				Field = new Field()
				{
					name = "base",
					offset = _offset.Value,
					type = _type,
				};
			}
			PathBox.SetField(Field);
		}

		private void SetTitle()
		{
			Text = _mode switch
			{
				Mode.Edit => $"Edit {(Watches.Count == 1 ? "Watch" : "Watches")}",
				Mode.Duplicate => "Duplicate Watch",
				_ => "??? Watch",
			};
		}

		private void Cancel_Click(object sender, EventArgs e)
		{
			DialogResult = DialogResult.Cancel;
			Close();
		}

		private void Ok_Click(object sender, EventArgs e)
		{
			switch (_mode)
			{
				case Mode.Duplicate:
					List<NW_Watch> tempWatchList = new();
					tempWatchList.AddRange(Watches);
					Watches.Clear();
					foreach (NW_Watch watch in tempWatchList)
					{
						Watches.Add(watch.Clone());
					}

					break;
				default:
					break;
			}
			bool good = DoEdit();

			if (good)
			{
				DialogResult = DialogResult.OK;
				Close();
			}
			else
			{
				MessageBox.Show("Invalid type.");
			}
		}

		private bool DoEdit()
		{
			if (Watches.Count == 1)
			{
				Watches[0].Notes = NotesBox.Text;
				Watches[0].path = PathBox.Text;
			}

			int address = 0;
			bool useBase = true;
			if (AddressBox.ToRawInt() == null)
				useBase = false;
			else
				address = AddressBox.ToRawInt()!.Value;

			string typeName = TypeBox.Text;

			Field? gf = null;
			if (useBase && !string.IsNullOrEmpty(typeName))
			{
				FieldType? baseType = _library.GetType(typeName);
				if (baseType != null)
				{
					gf = new()
					{
						name = "base",
						offset = address,
						type = baseType,
					};
				}
				else
				{
					return false;
				}
			}

			foreach (NW_Watch w in Watches)
				w.globalBase = gf;

			return true;
		}
	}
}
