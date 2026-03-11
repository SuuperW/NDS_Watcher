using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;

namespace NDS_Watcher.Layout
{
	[ExternalTool("NDS_Watcher")]
	public partial class UserLayoutForm : ToolFormBase, IExternalToolForm, IDialogParent
	{
		protected override string WindowTitleStatic => "NDS Watcher";

		[RequiredApi]
		public IMemoryApi MemoryApi { get; set; } = null!; // dumb reflection

		[ConfigPersist]
		public string SettingsJson
		{
			get
			{
				JsonObject j = new();
				j[nameof(NW_ToolSettings.RememberLastSession)] = Settings.RememberLastSession;

				JsonObject recentsJObj = new();
				JsonArray recentsJArr = new();
				for (int i = 0; i < Settings.RecentUserLayouts.Count; i++)
					recentsJArr.Add(JsonValue.Create(Settings.RecentUserLayouts[i]));
				recentsJObj.Add("List", recentsJArr);
				recentsJObj.Add(nameof(NW_ToolSettings.RecentUserLayouts.AutoLoad), Settings.RecentUserLayouts.AutoLoad);
				recentsJObj.Add(nameof(NW_ToolSettings.RecentUserLayouts.Frozen), Settings.RecentUserLayouts.Frozen);
				recentsJObj.Add(nameof(NW_ToolSettings.RecentUserLayouts.MAX_RECENT_FILES), Settings.RecentUserLayouts.MAX_RECENT_FILES);
				j[nameof(NW_ToolSettings.RecentUserLayouts)] = recentsJObj;

				return j.ToJsonString(new() { WriteIndented = false });
			}
			set
			{
				JsonObject j = (JsonObject)JsonNode.Parse(value)!;
				Settings.RememberLastSession = (bool)j[nameof(NW_ToolSettings.RememberLastSession)]!;

				JsonObject? recentsJObj = j[nameof(NW_ToolSettings.RecentUserLayouts)]?.AsObject();
				if (recentsJObj == null) return; // old settings
				JsonArray recentsJArr = recentsJObj["List"]!.AsArray();
				foreach (var jv in recentsJArr)
				{
					Settings.RecentUserLayouts.Add((string)jv!.AsValue()!);
				}
				Settings.RecentUserLayouts.AutoLoad = (bool)recentsJObj[nameof(NW_ToolSettings.RecentUserLayouts.AutoLoad)]!;
				Settings.RecentUserLayouts.Frozen = (bool)recentsJObj[nameof(NW_ToolSettings.RecentUserLayouts.Frozen)]!;
				Settings.RecentUserLayouts.MAX_RECENT_FILES = (int)recentsJObj[nameof(NW_ToolSettings.RecentUserLayouts.MAX_RECENT_FILES)]!;
			}
		}
		private NW_ToolSettings Settings { get; } = new();


		private MultiTypeLibrary _typeLibrary = new();
		private List<UserLayoutForm> _ulfs = new();
		private UserLayoutForm _primaryWindow;

		// TODO: These two should be config persisted.
		public string? lastOpenedLibraryDir;
		public string? lastOpenedSymbolsFile;


#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor.
		public UserLayoutForm()
#pragma warning restore CS8618 // They ARE non-null when exiting. See InitializeControls.
		{
			_primaryWindow = this;

			SuspendLayout();
			InitializeCommonMenus();
			ResumeLayout();

			if (false /*Settings.AutoLoadLibrary*/)
			{
				// todo
			}
			else
			{
				int clientWidth = ClientSize.Width;
				int clientHeight = ClientSize.Height - _mainToolStrip!.Height;

				_bigLoadButton = new()
				{
					Text = "Load library",
					Top = 3 + _mainToolStrip.Height,
					Left = 3,
					Width = clientWidth - 6,
					Height = clientHeight - 6,
				};
				_bigLoadButton.Click += LoadLibraryItem_Click;
				Controls.Add(_bigLoadButton);
			}

			this.Shown += PrimaryWindow_Shown;

			_deps = new(_primaryWindow)
			{
				symbols = new(),
				typeLibrary = _typeLibrary,
			};

			_ulfs.Add(this);
		}

		private void PrimaryWindow_Shown(object sender, EventArgs e)
		{
			if (Settings.RememberLastSession)
			{
				// todo
			}
		}

		protected override void UpdateAfter()
		{
			base.UpdateAfter();

			foreach (UserLayoutForm ulf in _ulfs)
				ulf.UpdateWatches(_deps.Memory);
		}
	}
}
