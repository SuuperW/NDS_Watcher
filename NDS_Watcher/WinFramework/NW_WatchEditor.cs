using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using BizHawk.Client.EmuHawk;

using NDS_Watcher.Layout;

using LibNW;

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

		public IWatch Watch { get; private set; }

		public Point InitialLocation { get; set;  } = new Point(0, 0);

		private readonly PathTextBox PathBox;
		private readonly TextBox NotesBox;
		private readonly HexTextBox? AddressBox;
		private readonly TextBox? TypeBox;

		private ITypeLibrary _library;
		private SymbolSet _symbols;

		private FieldType? _type;
		private uint? _offset;

		public NW_WatchEditor(WatchDependencys deps, IWatch watch, Mode mode = Mode.Edit) : base()
		{
			SuspendLayout();

			_library = deps.typeLibrary;
			_symbols = deps.symbols;
			Watch = watch;

			int rows = 2; // NW_Watch
			if (watch is TypeOverrideWatch) rows = 4;

			ClientSize = new(320, 30 + rows * 30);
			TableLayoutPanel tlpMain = new()
			{
				ColumnStyles = { new(), new() },
				Location = new(this.Padding.Left, this.Padding.Top),
				Size = new(
					this.ClientSize.Width - this.Padding.Horizontal - 6,
					this.ClientSize.Height - this.Padding.Bottom - 30),
				Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
			};
			for (int i = 0; i < rows + 1; i++) tlpMain.RowStyles.Add(new());
			Controls.Add(tlpMain);
			int row = 0;

			// AnchorStyle.Left makes it centered in the row
			Label label1 = new() { Anchor = AnchorStyles.Left, Text = "Path:", AutoSize = true };
			PathBox = new(_symbols)
			{
				Size = new(220, 20),
				Anchor = AnchorStyles.Left | AnchorStyles.Right
			};
			PathBox.SetType(watch.Parent?.GetExpectedType());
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

			if (watch is TypeOverrideWatch)
			{
				Label label3 = new()  { Anchor = AnchorStyles.Left, Text = "Address:", AutoSize = true };
				AddressBox = new() {
					MaxLength = 8,
					Nullable = false,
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
			}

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

		private void NWWatchNewWatch_Load(object sender, EventArgs e)
		{
			if (InitialLocation.X > 0 || InitialLocation.Y > 0)
			{
				Location = InitialLocation;
			}


			NotesBox.Text = Watch.Notes;
			PathBox.Select();

			if (Watch is NW_Watch basicWatch)
			{
				PathBox.Text = basicWatch.Path;
			}
			else if (Watch is TypeOverrideWatch overrideWatch)
			{
				PathBox.Text = overrideWatch.Path;
				if (overrideWatch.Type != null)
				{
					uint CS1690_IsStupid = overrideWatch.address;
					AddressBox!.Text = CS1690_IsStupid.ToString("X");
					TypeBox!.Text = overrideWatch.Type.Name;
				}

				TypeBox!.AutoCompleteMode = AutoCompleteMode.Suggest;
				TypeBox.AutoCompleteSource = AutoCompleteSource.CustomSource;
				TypeBox.AutoCompleteCustomSource.AddRange(_library.EnumerateTypeNames().ToArray());

				TypeBox.TextChanged += (s, e) =>
				{
					if (TypeBox.AutoCompleteCustomSource.Contains(TypeBox.Text))
					{
						TypeBox.BackColor = AddressBox!.BackColor;
						_type = _library.GetType(TypeBox.Text)!;
					}
					else
					{
						_type = null;
					}
				};
				TypeBox.Leave += (s, e) =>
				{
					if (!TypeBox.AutoCompleteCustomSource.Contains(TypeBox.Text) && !string.IsNullOrEmpty(TypeBox.Text))
						TypeBox.BackColor = Color.Red;
				};

				AddressBox!.TextChanged += (s, e) =>
				{
					_offset = (uint?)AddressBox.ToLong();
				};

				_offset = (uint?)AddressBox.ToLong();
				_type = _library.GetType(TypeBox.Text);
			}
		}

		private void SetTitle()
		{
			Text = _mode switch
			{
				Mode.Edit => "Edit Watch",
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
					Watch = Watch.Clone();

					break;
				default:
					break;
			}
			string? error = DoEdit();

			if (error == null)
			{
				DialogResult = DialogResult.OK;
				Close();
			}
			else
			{
				MessageBox.Show(error);
			}
		}

		private string? DoEdit()
		{
			if (Watch is NW_Watch basicWatch)
			{
				basicWatch.Path = PathBox.Text;
			}
			else if (Watch is TypeOverrideWatch overrideWatch)
			{
				TypeOverrideWatch backup = (overrideWatch.Clone() as TypeOverrideWatch)!;
				overrideWatch.Path = PathBox.Text;
				overrideWatch.address = (uint)AddressBox!.ToLong()!.Value;

				string typeName = TypeBox!.Text;
				if (!string.IsNullOrEmpty(typeName))
				{
					FieldType? baseType = _library.GetType(typeName);
					if (baseType != null)
						overrideWatch.Type = baseType;
					else
						return "Invalid type.";
				}
				else
				{
					overrideWatch.Type = null;
				}

				if (overrideWatch.GetExpectedType() == Primitive_Void.Instance)
				{
					overrideWatch.Path = backup.Path;
					overrideWatch.address = backup.address;
					overrideWatch.Type = backup.Type;
					return "Group cannot have void type.";
				}
			}

			Watch.Notes = NotesBox.Text;

			return null;
		}
	}
}
