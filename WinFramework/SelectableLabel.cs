using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NDS_Watcher.Layout
{
	/// <summary>
	/// The designeer is broken. It sucks.
	/// </summary>
	internal class SelectableLabel : TextBox
	{
		public SelectableLabel() : base()
		{
			BackColor = SystemColors.Control;
			BorderStyle = BorderStyle.None;
			ReadOnly = true;
			TabStop = false;
			graphics = CreateGraphics();
			Text = "label";
			HideSelection = true;
			TextAlign = HorizontalAlignment.Center; // Default alignment crops a couple pixels on the left
			ContextMenu = new(); // sad that null doesn't work

			base.AutoSize = false;
		}

		private Graphics graphics;

		private bool _autoSize = true;
		[EditorBrowsable(EditorBrowsableState.Always)]
		public override bool AutoSize
		{
			get => _autoSize;
			set
			{
				_autoSize = value;
				if (value) DoAutoSize();
			}
		}


		private void DoAutoSize()
		{
			SizeF size = graphics.MeasureString(Text, Font);
			Width = (int)Math.Ceiling(size.Width);
			Height = (int)Math.Ceiling(size.Height);
		}

		protected override void OnTextChanged(EventArgs e)
		{
			base.OnTextChanged(e);
			if (_autoSize) DoAutoSize();
		}

		protected override void Dispose(bool disposing)
		{
			base.Dispose(disposing);
			graphics.Dispose();
		}

		protected override void InitLayout()
		{
			base.InitLayout();
			BackColor = Parent!.BackColor;
		}

		protected override void OnMouseUp(MouseEventArgs mevent)
		{
			base.OnMouseUp(mevent);
			HideCaret(Handle);
		}

		protected override void OnGotFocus(EventArgs e)
		{
			base.OnGotFocus(e);
			HideCaret(Handle);
		}
		protected override void OnLostFocus(EventArgs e)
		{
			base.OnLostFocus(e);
			DeselectAll();
			HideCaret(Handle);
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			bool alt = ModifierKeys == Keys.Alt;
			if (alt) SelectionLength = 0;
			base.OnMouseDown(e);
		}

		[DllImport("User32.dll")]
		private static extern bool HideCaret(IntPtr hWnd);
	}
}
