using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using BizHawk.Client.Common;
using BizHawk.Client.EmuHawk;
using BizHawk.Emulation.Common;

namespace NDS_Watcher
{
	[ExternalTool("NDS_Watcher")]
	internal partial class NDS_WatcherForm : ToolFormBase, IExternalToolForm, IToolFormAutoConfig
	{
		protected override string WindowTitleStatic => "NDS Watcher";

		[RequiredApi]
		public IMemoryApi memoryApi { get; set; } = null!; // dumb reflection

		private Dictionary<string, Field> globalSymbols = new();

		private MultiTypeLibrary typeLibrary = new();

		private List<NWWatch> PrimaryWatches = new();

		public class NWSettings
		{
			public bool RememberLastSession { get; set; } = true;
			public List<string> LastLibrarys { get; set; } = [];
			public List<string> LastSymbolsFiles { get; set; } = [];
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

				return j.ToJsonString(new() { WriteIndented = false });
			}
			set
			{
				System.Text.Json.Nodes.JsonObject j = (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(value)!;
				Settings.RememberLastSession = (bool)j[nameof(NWSettings.RememberLastSession)]!;
				Settings.LastLibrarys = j[nameof(NWSettings.LastLibrarys)]!.AsArray().Select(x => (string)x!).ToList();
				Settings.LastSymbolsFiles = j[nameof(NWSettings.LastSymbolsFiles)]!.AsArray().Select(x => (string)x!).ToList();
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

		private void LoadLibrary(string path)
		{
			SetStatus("Loading type library...");
			typeLibrary.Libraries.Add(new(path));

			CurrentLibraries.Add(path);
			LastOpenedLibraryDir = path;
			if (Settings.RememberLastSession) Settings.LastLibrarys.Add(path);
			SetStatus(null);
		}

		private void TestTextbox_TextChanged(object sender, EventArgs e)
		{
			UpdateAfter();
		}

		private void LoadSymbols(string path)
		{
			// Should be fields on a single UserType for the globals....?
			// If there are any issues with current system, regarding lack of parsing logic.
			string[] fileContents = File.ReadAllLines(path);
			foreach (string line in fileContents)
			{
				if (string.IsNullOrWhiteSpace(line)) return;
				string trimmed = line.Trim();

				string[] parts = trimmed.Split(' ');
				if (parts.Length != 3) throw new Exception($"Invalid symbol line: {trimmed}");

				if (parts[0].StartsWith("0x")) parts[0] = parts[0].Substring(2);
				int address = (int)Convert.ToUInt32(parts[0], 16);

				FieldType type = typeLibrary.GetType(parts[2]) ?? throw new Exception($"Unknown type {parts[2]}");
				globalSymbols.Add(parts[1], new Field() {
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
			StructReader.memory = memoryApi;

			if (Settings.RememberLastSession)
			{
				List<string> temp = Settings.LastLibrarys.ToList();
				Settings.LastLibrarys.Clear();
				foreach (string path in temp)
					LoadLibrary(path);
				temp = Settings.LastSymbolsFiles.ToList();
				Settings.LastSymbolsFiles.Clear();
				foreach (string path in temp)
					LoadSymbols(path);

				UpdateUIAfterLibraryLoad();
			}
		}

		protected override void UpdateAfter()
		{
			base.UpdateAfter();

			WatchesRoll.Refresh();
		}

		public string GetValue(string watchPath)
		{
			if (watchPath.Length == 0)
				return "";

			(string symbolName, string remainingPath) = StructReader.GetFirstPathPartAndRemaining(watchPath);

			if (globalSymbols.TryGetValue(symbolName, out Field gfield))
			{
				StructReader reader = new(gfield.offset, gfield.type);
				return reader.Read(remainingPath);
			}
			else
			{
				return $"Unknown symbol {symbolName}";
			}
		}
		public string GetValue(NWWatch watch)
		{
			return GetValue(watch.path);
		}
	}
}
