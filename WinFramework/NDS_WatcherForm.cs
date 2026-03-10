using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;

namespace NDS_Watcher
{
	[ExternalTool("NDS_Watcher")]
	internal partial class NDS_WatcherForm : ToolFormBase, IExternalToolForm, IToolFormAutoConfig
	{
		protected override string WindowTitleStatic => "NDS Watcher";

		[RequiredApi]
		public IMemoryApi memoryApi { get; set; } = null!; // dumb reflection

		internal MultiTypeLibrary typeLibrary = new();

		internal SymbolSet symbols = new();

		private List<NW_Watch> PrimaryWatches = new();

		public class NWSettings
		{
			public bool RememberLastSession { get; set; } = true;
			public List<string> LastLibrarys { get; set; } = [];
			public List<string> LastSymbolsFiles { get; set; } = [];

			public RecentFiles RecentUserLayouts { get; set; } = new();
		}
		[ConfigPersist]
		public string SettingsJson
		{
			get
			{
				System.Text.Json.Nodes.JsonObject j = new();
				j[nameof(NWSettings.RememberLastSession)] = Settings.RememberLastSession;
				j[nameof(NWSettings.LastLibrarys)] = new System.Text.Json.Nodes.JsonArray(
					Settings.LastLibrarys.Select(x => System.Text.Json.Nodes.JsonValue.Create(x)).ToArray());
				j[nameof(NWSettings.LastSymbolsFiles)] = new System.Text.Json.Nodes.JsonArray(
					Settings.LastSymbolsFiles.Select(x => System.Text.Json.Nodes.JsonValue.Create(x)).ToArray());

				System.Text.Json.Nodes.JsonObject recentsJObj = new();
				System.Text.Json.Nodes.JsonArray recentsJArr = new();
				for (int i = 0; i < Settings.RecentUserLayouts.Count; i++)
					recentsJArr.Add(System.Text.Json.Nodes.JsonValue.Create(Settings.RecentUserLayouts[i]));
				recentsJObj.Add("List", recentsJArr);
				recentsJObj.Add(nameof(NWSettings.RecentUserLayouts.AutoLoad), Settings.RecentUserLayouts.AutoLoad);
				recentsJObj.Add(nameof(NWSettings.RecentUserLayouts.Frozen), Settings.RecentUserLayouts.Frozen);
				recentsJObj.Add(nameof(NWSettings.RecentUserLayouts.MAX_RECENT_FILES), Settings.RecentUserLayouts.MAX_RECENT_FILES);
				j[nameof(NWSettings.RecentUserLayouts)] = recentsJObj;

				return j.ToJsonString(new() { WriteIndented = false });
			}
			set
			{
				System.Text.Json.Nodes.JsonObject j = (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(value)!;
				Settings.RememberLastSession = (bool)j[nameof(NWSettings.RememberLastSession)]!;
				Settings.LastLibrarys = j[nameof(NWSettings.LastLibrarys)]!.AsArray().Select(x => (string)x!).ToList();
				Settings.LastSymbolsFiles = j[nameof(NWSettings.LastSymbolsFiles)]!.AsArray().Select(x => (string)x!).ToList();

				System.Text.Json.Nodes.JsonObject? recentsJObj = j[nameof(NWSettings.RecentUserLayouts)]?.AsObject();
				if (recentsJObj == null) return; // old settings
				System.Text.Json.Nodes.JsonArray recentsJArr = recentsJObj["List"]!.AsArray();
				foreach (var jv in recentsJArr)
				{
					Settings.RecentUserLayouts.Add((string)jv!.AsValue()!);
				}
				Settings.RecentUserLayouts.AutoLoad = (bool)recentsJObj[nameof(NWSettings.RecentUserLayouts.AutoLoad)]!;
				Settings.RecentUserLayouts.Frozen = (bool)recentsJObj[nameof(NWSettings.RecentUserLayouts.Frozen)]!;
				Settings.RecentUserLayouts.MAX_RECENT_FILES = (int)recentsJObj[nameof(NWSettings.RecentUserLayouts.MAX_RECENT_FILES)]!;
			}
		}
		public NWSettings Settings { get; set; } = new();

		private string? LastOpenedLibraryDir;
		private string? LastOpenedSymbolsFile;

		private List<string> CurrentLibraries = [];
		private List<string> CurrentSymbols = [];

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor.
		public NDS_WatcherForm()
#pragma warning restore CS8618 // They ARE non-null when exiting. See InitializeControls.
		{
			InitializeControls();

			this.Shown += NDS_WatcherForm_Shown;

			// TODO:
			/*
			 * 1) Load symbols files
			 * 2) (Perhaps it can auto-load when opening a layout. Or just remember last user-loaded library+symbols files.)
			 * 3) Load layouts from user-specified file (optionally in new window).
			 * 4) All the layout logics.
			 */
		}

		public DepsForLoad GetDeps()
		{
			return new()
			{
				memory = memoryApi,
				symbols = symbols,
				typeLibrary = typeLibrary,
			};
		}

		private void LoadLibrary(string path)
		{
			SetStatus("Loading type library...");
			typeLibrary.libraries.Add(new(path));

			CurrentLibraries.Add(path);
			LastOpenedLibraryDir = path;
			if (Settings.RememberLastSession) Settings.LastLibrarys.Add(path);
			SetStatus(null);
		}

		private void LoadSymbols(string path)
		{
			// Should be fields on a single UserType for the globals....?
			// If there are any issues with current system, regarding lack of parsing logic.
			string[] fileContents = File.ReadAllLines(path);
			foreach (string line in fileContents)
			{
				if (string.IsNullOrWhiteSpace(line)) continue;
				string trimmed = line.Trim();

				string[] parts = trimmed.Split(' ');
				if (parts.Length != 3) throw new Exception($"Invalid symbol line: {trimmed}");

				if (parts[0].StartsWith("0x")) parts[0] = parts[0].Substring(2);
				uint address = Convert.ToUInt32(parts[0], 16);

				FieldType type = typeLibrary.GetType(parts[2]) ?? throw new Exception($"Unknown type {parts[2]}");
				symbols.Add(parts[1], new Field() {
					name = parts[1],
					offset = address,
					type = type
				});
			}

			CurrentSymbols.Add(path);
			LastOpenedSymbolsFile = path;
			if (Settings.RememberLastSession) Settings.LastSymbolsFiles.Add(path);
		}

		private void NDS_WatcherForm_Shown(object sender, EventArgs e)
		{
			if (Settings.RememberLastSession)
			{
				List<string> temp = Settings.LastLibrarys.ToList();
				Settings.LastLibrarys.Clear();
				foreach (string path in temp)
				{
					try
					{
						if (!Directory.Exists(path))
						{
							MessageBox.Show($"Remembered library path {path} does not exist. It will be removed from the list.");
							continue;
						}
						LoadLibrary(path);
					}
					catch (Exception ex) when (!System.Diagnostics.Debugger.IsAttached)
					{
						if (MessageBox.Show($"Error while loading remembered library {path}. Remove from list?\n\n{ex.Message}", "Error", MessageBoxButtons.OKCancel) != DialogResult.OK)
						{
							Settings.LastLibrarys.Add(path);
						}
					}
				}
				temp = Settings.LastSymbolsFiles.ToList();
				Settings.LastSymbolsFiles.Clear();
				foreach (string path in temp)
				{
					try
					{
						if (!File.Exists(path))
						{
							MessageBox.Show($"Remembered symbols path {path} does not exist. It will be removed from the list.");
							continue;
						}
						LoadSymbols(path);
					}
					catch (Exception ex) when (!System.Diagnostics.Debugger.IsAttached)
					{
						if (MessageBox.Show($"Error while loading remembered symbols {path}. Remove from list?\n\n{ex.Message}", "Error", MessageBoxButtons.OKCancel) != DialogResult.OK)
						{
							Settings.LastSymbolsFiles.Add(path);
						}
					}
				}

				UpdateUIAfterLibraryLoad();
			}
		}

		protected override void UpdateAfter()
		{
			base.UpdateAfter();

			WatchesRoll.Refresh();
			foreach (Layout.UserLayoutForm ulf in _ulfs)
				ulf.UpdateWatches(memoryApi);
		}

		// for Lua access
		public string ReadPath(string path)
		{
			return StructReader.Get(path, memoryApi, symbols).Read();
		}
		public uint GetAddress(string path)
		{
			ReadInfo info = StructReader.Get(path, memoryApi, symbols);
			if (info.error != null)
				return uint.MaxValue;
			else
				return info.address;
		}

		public void SetVisible(bool value)
		{
			if (value) this.Show();
			else this.Hide();
		}
	}
}
