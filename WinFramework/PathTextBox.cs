using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NDS_Watcher
{
	internal class PathTextBox : TextBox
	{
		private MultiTypeLibrary _library;
		private Color _validColor;

		public PathTextBox(MultiTypeLibrary library) : base()
		{
			_library = library;
			_validColor = ForeColor;

			AutoCompleteMode = AutoCompleteMode.Suggest;
			AutoCompleteSource = AutoCompleteSource.CustomSource;
			AutoCompleteCustomSource.AddRange(_library.GetSuggestions(""));
		}

		private string lastTextUpToLastDot = "";

		protected override void OnTextChanged(EventArgs e)
		{
			int indexOfLast = Text.LastIndexOf('.');
			string upTo = Text.Substring(0, indexOfLast + 1);
			if (upTo != lastTextUpToLastDot)
			{
				lastTextUpToLastDot = upTo;
				AutoCompleteCustomSource.Clear();
				string[] suggests = _library.GetSuggestions(upTo);
				if (suggests.Length != 0)
				{
					ForeColor = _validColor;
					string[] realSuggests = new string[suggests.Length];
					for (int i = 0; i < suggests.Length; i++)
						realSuggests[i] = upTo + suggests[i];
					AutoCompleteCustomSource.AddRange(realSuggests);
				}
				else
				{
					ForeColor = Color.Red;
				}
			}

			base.OnTextChanged(e);
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			base.OnKeyDown(e);

			if (e.KeyCode == Keys.Tab || e.KeyCode == Keys.Enter)
			{
				if (AutoCompleteCustomSource.Contains(Text))
				{
					Text += ".";
					e.Handled = true;
				}
			}
		}
	}
}
