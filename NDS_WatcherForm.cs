using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;
using BizHawk.Emulation.Common;

namespace NDS_Watcher
{
	[ExternalTool("NDS_Watcher")]
	internal class NDS_WatcherForm : ToolFormBase, IExternalToolForm, IToolFormAutoConfig
	{
		protected override string WindowTitleStatic => "NDS Watcher";

		private Label testLabel;

		private MenuStrip MainToolStrip;

		private StructReader test;

		[RequiredApi]
		public IMemoryApi memoryApi { get; set; } = null!; // dumb reflection

		public NDS_WatcherForm()
		{
			SuspendLayout();
			Controls.Add(new Label { AutoSize = true, Text = "This is version 1.", Top = 16 });
			testLabel = new()
			{
				AutoSize = true,
				Text = "0",
				Left = 10,
				Top = 44,
			};
			Controls.Add(testLabel);

			MainToolStrip = new();
			MainToolStrip.Items.Add(new ToolStripMenuItem("Settings"));
			Controls.Add(MainToolStrip);

			ResumeLayout(performLayout: false);
			PerformLayout();

			UserType.LoadTypeLibrary("C:\\Users\\W\\Documents\\dev\\bizhawk\\NDS_Watcher\\mkds_v1");
			test = new(0x0217ACF8, UserType.GetType("racerData*")!);

			this.Shown += NDS_WatcherForm_Shown;

			// TODO:
			/*
			 * 2) Load all types from a user-specified directory. (Perhaps it can auto-load when opening a layout.)
			 * 3) Load layouts from user-specified file (optionally in new window).
			 * 4) All the layout logics.
			 */
		}

		private void NDS_WatcherForm_Shown(object sender, EventArgs e)
		{
			StructReader.memory = memoryApi;
		}

		protected override void UpdateAfter()
		{
			base.UpdateAfter();

			testLabel.Text = test.Read("position");
		}
	}
}
