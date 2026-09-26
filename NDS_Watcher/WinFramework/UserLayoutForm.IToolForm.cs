using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;
using BizHawk.Emulation.Common;

using LibNW;

namespace NDS_Watcher.Layout
{
	[ExternalTool("NDS_Watcher")]
	public partial class UserLayoutForm : ToolFormBase, IExternalToolForm, IDialogParent
	{
		protected override string WindowTitleStatic => "NDS Watcher";

		[RequiredApi]
		public IMemoryApi MemoryApi { get; set; } = null!; // dumb reflection

		[RequiredService]
		public IDebuggable DebugCore { get; set; } = null!; // dumb reflection

		[ConfigPersist]
		public string SettingsJson
		{
			get
			{
				JsonObject j = new();
				j["rememberLastSession"] = Settings.RememberLastSession;
				j["autoLoadLibrarys"] = Settings.AutoLoadLibrarys;

				JsonObject recentsJObj = new();
				JsonArray recentsJArr = new(); // type RecentFiles doesn't implement IEnumerable<string> ... so we are forced to inline JsonExt.SetArray!
				for (int i = 0; i < Settings.RecentUserLayouts.Count; i++)
					recentsJArr.Add(Settings.RecentUserLayouts[i]);
				recentsJObj["list"] = recentsJArr;
				recentsJObj["frozen"] = Settings.RecentUserLayouts.Frozen;
				recentsJObj["max"] = Settings.RecentUserLayouts.MAX_RECENT_FILES;
				j["recentLayouts"] = recentsJObj;

				j.SetArray("lastLibrarys", Settings.LastLibrarySet);
				j.SetArray("lastLayouts", Settings.LastSessionLayouts);

				return j.ToJsonString(new() { WriteIndented = false });
			}
			set
			{
				JsonObject j = JsonNode.Parse(value)!.EnsureObject();
				Settings.RememberLastSession = j.GetBool("rememberLastSession", false);
				Settings.AutoLoadLibrarys = j.GetBool("autoLoadLibrarys", true);

				JsonNode? recents = j["recentLayouts"];
				if (recents == null || recents.GetValueKind() != System.Text.Json.JsonValueKind.Object)
				{
					Settings.RecentUserLayouts = new();
				}
				else
				{
					JsonObject recentsJObj = recents.AsObject();
					JsonArray recentsJArr = recentsJObj.GetArray("list", true);
					Settings.RecentUserLayouts.Frozen = false;
					Settings.RecentUserLayouts.Clear();
					foreach (var jv in recentsJArr)
						Settings.RecentUserLayouts.Add((string)jv!.AsValue()!);
					Settings.RecentUserLayouts.Frozen = j.GetBool("frozen", false);
					Settings.RecentUserLayouts.MAX_RECENT_FILES = j.GetInt("max", Settings.RecentUserLayouts.MAX_RECENT_FILES);
				}

				Settings.LastLibrarySet = j.GetArray<string>("lastLibrarys", true).ToArray();
				Settings.LastSessionLayouts = j.GetArray<string>("lastLayouts", true).ToArray();
			}
		}

		private bool _active = true;
		private bool _hidden = false;
		// We still need the original IsActive logic, because somehow FormClosed doesn't happen until after the next UpdateAfter.
		public override bool IsActive => base.IsActive && _active;

		private bool _userClosing;
		private const int WM_SYSCOMMAND = 0x0112;
		private const int SC_CLOSE = 0xF060;

		private NW_ToolSettings _settings = new();
		private NW_ToolSettings Settings => _primaryWindow._settings;


		private MultiTypeLibrary _typeLibrary
		{
			get => (MultiTypeLibrary)_deps.typeLibrary;
			set => _deps.typeLibrary = value;
		}
		private List<UserLayoutForm> _ulfs = new();
		private UserLayoutForm _primaryWindow;

		private List<DebugForm> _debugForms = new();

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor.
		public UserLayoutForm()
#pragma warning restore CS8618 // They ARE non-null when exiting. See InitializeControls.
		{
			_primaryWindow = this;

			SuspendLayout();
			InitializeControls();
			ResumeLayout();

			this.FormClosing += PrimaryWindow_FormClosing;
			this.Shown += PrimaryWindow_Shown;
			this.VisibleChanged += PrimaryWindow_VisibleChanged;

			_deps = new(_primaryWindow)
			{
				symbols = new(),
				typeLibrary = new MultiTypeLibrary(),
			};

			_ulfs.Add(this);
		}

		protected override void WndProc(ref Message m)
		{
			// The CloseReason given by event args in FormClosing and FormClosed lies.
			if (m.Msg == WM_SYSCOMMAND && ((int)m.WParam & 0xFFF0) == SC_CLOSE)
				_userClosing = true;
			base.WndProc(ref m);
		}

		private void PrimaryWindow_FormClosing(object sender, FormClosingEventArgs e)
		{
			if (_userClosing)
			{
				// We can't let our IExternalToolForm be disposed! (if any other windows exist)
				if (_primaryWindow._ulfs.Count > 1)
				{
					e.Cancel = true;
					this.Hide();
					_hidden = true;
					UserLayoutForm_FormClosed(sender, new(e.CloseReason));
					_userClosing = false;
				}
			}
			else
			{
				CloseTool();
			}
		}

		private void PrimaryWindow_Shown(object sender, EventArgs e)
		{
			if (Settings.RememberLastSession && Settings.LastSessionLayouts.Length > 0)
			{
				LoadLayout(Settings.LastSessionLayouts[0]);
				for (int i = 1; i < Settings.LastSessionLayouts.Length; i++)
				{
					UserLayoutForm ulf = new(_primaryWindow);
					ulf.LoadLayout(Settings.LastSessionLayouts[i]);
					ulf.Show();
					AddWindow(ulf);
				}
			}
			else if (Settings.AutoLoadLibrarys && Settings.LastLibrarySet.Length > 0)
			{
				try
				{
					for (int i = 0; i < Settings.LastLibrarySet.Length; i++)
					{
						LoadLibrary(Settings.LastLibrarySet[i]);
					}
				}
				catch (Exception ex)
				{
					MessageBox.Show("Failed to auto-load library.\n" + ex.Message, "error");
					_bigLoadButton.Visible = true;
					_typeLibrary = new();
					_currentLibraries = new();
				}
			}
			else
			{
				_bigLoadButton.Visible = true;
			}
		}

		private void PrimaryWindow_VisibleChanged(object sender, EventArgs e)
		{
			if (this.Visible && !_ulfs.Contains(this))
			{
				// re-opening by telling BizHawk to open the tool when another window was already open
				this.Hide();
				_ulfs[0].BringToFront();
			}
		}

		private void CloseTool()
		{
			if (_primaryWindow != this) throw new Exception("Only the primary window can close the tool!");
			if (!_active) return; // already closed

			Settings.LastSessionLayouts = _ulfs.Where(static f => f.filename != null).Select(static f => f.filename!).ToArray();
			Settings.LastLibrarySet = _ulfs[_ulfs.Count - 1]._currentLibraries.ToArray();
			_active = false;
		}

		protected override void UpdateAfter()
		{
			base.UpdateAfter();

			foreach (UserLayoutForm ulf in _ulfs)
				ulf.UpdateWatches(_deps.Memory);

			foreach (DebugForm df in _debugForms)
				df.UpdateCaptureList();
		}
	}
}
