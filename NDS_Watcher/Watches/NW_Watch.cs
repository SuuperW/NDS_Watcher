using System.IO;
using System.Text.Json.Nodes;

using BizHawk.Client.Common;

using LibNW;

namespace NDS_Watcher
{
	public class NW_Watch : IPathedWatch
	{
		public static int WATCH_TYPE = 1;

		public string Path { get; set; } = "";

		public string Notes { get; set; } = "";

		public IWatch? Parent { get; set; }

		private SymbolSet _symbols;

		public ReadInfo LastRead { get; private set; } = new("unread");

		public NW_Watch(string path, SymbolSet symbols, IWatch? watchBase = null)
		{
			_symbols = symbols;
			Parent = watchBase;
			// Settings Path reads Parent and _symbols
			Path = path;
		}

		public FieldType GetExpectedType() => _symbols.GetExpectedType(Path, Parent?.GetExpectedType());

		private ReadInfo GetUpdatedInfo(IMemoryApi memoryApi)
		{
			if (Parent == null)
				return StructReader.Get(Path, memoryApi, _symbols);

			ReadInfo parentRead = Parent.LastRead;
			if (parentRead.error != null)
				return parentRead;
			
			return StructReader.Get(Path, memoryApi, parentRead.address, parentRead.type);
		}

		public JsonObject ToJson()
		{
			JsonObject j = new();
			j["version"] = 3;
			j["watch_type"] = WATCH_TYPE;
			j["path"] = Path;
			j["notes"] = Notes;

			return j;
		}

		public ReadInfo Update(IMemoryApi memoryApi)
		{
			LastRead = GetUpdatedInfo(memoryApi);
			return LastRead;
		}

		public void Save(BinaryWriter stream)
		{
			stream.Write(WATCH_TYPE);
			// version
			stream.Write((byte)2);

			stream.Write(Path);
			stream.Write(Notes);
		}

		public static NW_Watch Load(BinaryReader stream, IWatch? parent, SymbolSet symbols)
		{
			int version = stream.ReadByte();
			if (version == 2)
			{
				string path = stream.ReadString();
				string notes = stream.ReadString();
				NW_Watch watch = new(path, symbols, parent);
				watch.Notes = notes;
				return watch;
			}
			else
				throw new InvalidDataException();
		}

		public static NW_Watch Load(JsonObject json, IWatch? parent, SymbolSet symbols)
		{
			if (json.GetInt("watch_type") != WATCH_TYPE) throw new InvalidDataException("Incorrect watch type.");
			int version = json.GetInt("version", 3);
			string path = json.GetString("path", "");

			NW_Watch watch = new(path, symbols, parent);
			watch.Notes = json.GetString("notes", "");
			return watch;
		}

		public IWatch Clone()
		{
			return new NW_Watch(Path, _symbols, Parent)
			{
				Notes = Notes,
				LastRead = LastRead,
			};
		}
	}
}
