using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NDS_Watcher
{
	/// <summary>
	/// TextBox controls have a AutoCompleteMode + related properties. Unfortunately, they are stupid stupid stupid: AutoCompleteCustomSource corrupts the heap.
	/// They also just don't do exactly what I want.
	/// </summary>
	internal class PathTextBox : Panel
	{
		private SymbolSet _symbols;
		private Color _validColor;
		private Field? _field;

		private TextBox _box;
		private ListBox _list;

		private List<string> _suggestions = new();
		private string? _selectedSuggestion;

		public int MaxDisplayedSuggestions = 10;

		public PathTextBox(SymbolSet symbols) : base()
		{
			_symbols = symbols;
			_validColor = ForeColor;

			_box = new();
			_box.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
			this.Controls.Add(_box);
			_box.Width = this.Width;
			_box.TextChanged += BoxTextChanged;
			_box.KeyDown += BoxKeyDown;

			// Setting auto complete mode enables standard keyboard behaviors that ought to be the default.
			_box.AutoCompleteMode = AutoCompleteMode.Suggest;

			_list = new();
			_list.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
			this.Controls.Add(_list);
			_list.Top = _box.Bottom;
			_list.Width = this.Width;
			_list.Visible = false;
			_list.SelectedIndexChanged += List_SelectedIndexChanged;
			_list.Click += List_Click;
			
			this.Height = _box.Height;
		}

		private bool _skipShowingSuggestions = false;
		private void ApplySelectedSuggestion()
		{
			if (_list.Visible && _selectedSuggestion != null)
			{
				int indexOfLast = _box.Text.LastIndexOf('.');
				string upTo = _box.Text.Substring(0, indexOfLast + 1);
				string ss = _selectedSuggestion;
				_selectedSuggestion = null;
				_skipShowingSuggestions = true;
				_box.Text = upTo + ss;

				_box.Select();
				_box.Select(_box.Text.Length, 0);
			}
		}

		private bool _applySelection = false;
		private void List_Click(object sender, EventArgs e)
		{
			_applySelection = true;
		}

		private void List_SelectedIndexChanged(object sender, EventArgs e)
		{
			if (_list.SelectedIndex == -1)
				_selectedSuggestion = null;
			else
			{
				_selectedSuggestion = (string)_list.SelectedItem;
				if (_applySelection) ApplySelectedSuggestion();
			}

			_applySelection = false;
		}

		private void BoxKeyDown(object sender, KeyEventArgs e)
		{
			switch (e.KeyCode)
			{
				case Keys.Down:
					if (_list.Visible == false) UpdateSuggestionsDisplay();
					if (_list.Visible)
					{
						if (_list.SelectedIndex < _list.Items.Count)
							_list.SelectedIndex++;
					}
					break;
				case Keys.Up:
					if (_list.Visible == false) UpdateSuggestionsDisplay();
					if (_list.Visible)
					{
						if (_list.SelectedIndex > 0)
							_list.SelectedIndex--;
						else if (_list.SelectedIndex == -1)
							_list.SelectedIndex = 0;
					}
					break;
				case Keys.Tab:
				case Keys.Return:
					ApplySelectedSuggestion();
					break;
			}
		}

		public void SetField(Field? field)
		{
			_field = field;
			HideSuggestions();
			UpdateSuggestions(true);
		}

		private void UpdateSuggestions(bool force = false)
		{
			int indexOfLast = _box.Text.LastIndexOf('.');
			string upTo = _box.Text.Substring(0, indexOfLast + 1);
			if (upTo != lastTextUpToLastDot || force)
			{
				lastTextUpToLastDot = upTo;
				string[] suggests = _symbols.GetSuggestions(upTo, _field);
				if (suggests.Length != 0)
					ForeColor = _validColor;
				else
					ForeColor = Color.Red;
				_suggestions = suggests.ToList();
			}
		}

		private string lastTextUpToLastDot = "";
		private void BoxTextChanged(object sender, EventArgs e)
		{
			if (!_skipShowingSuggestions)
			{
				UpdateSuggestions();
				UpdateSuggestionsDisplay();
			}
			else
			{
				HideSuggestions();
				_skipShowingSuggestions = false;
			}
		}

		private void HideSuggestions()
		{
			_selectedSuggestion = null;
			this.Height = _box.Height;
			_list.Visible = false;
		}

		private void UpdateSuggestionsDisplay()
		{
			int indexOfLast = _box.Text.LastIndexOf('.');
			string lastPart = _box.Text.Substring(indexOfLast + 1).ToLower();
			string? ss = _selectedSuggestion;

			_list.Items.Clear();
			for (int i = 0; i < _suggestions.Count; i++)
			{
				if (_suggestions[i].ToLower().Contains(lastPart))
					_list.Items.Add(_suggestions[i]);
			}

			if (ss != null)
			{
				_list.SelectedIndex = _list.Items.IndexOf(ss);
			}

			int count = Math.Min(_list.Items.Count, MaxDisplayedSuggestions);
			if (count != 0)
			{
				_list.Height = _list.ItemHeight * MaxDisplayedSuggestions;
				_list.Visible = true;
				this.Height = _list.Bottom;
				SetBoundsCore(this.Left, this.Top, this.Width, _list.Bottom, BoundsSpecified.Size);
			}
			else
			{
				_list.Visible = false;
				this.Height = _box.Height;
			}
		}
	}
}
