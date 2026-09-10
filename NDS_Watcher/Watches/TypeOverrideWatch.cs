using System;
using System.IO;
using System.Text.Json.Nodes;
using BizHawk.Client.Common;

using NDS_Watcher.Layout;

using LibNW;

namespace NDS_Watcher
{
	internal class TypeOverrideWatch : IPathedWatch
	{
		public static int WATCH_TYPE = 2;

		public ReadInfo LastRead { get; private set; } = new("unread");

		public string Notes { get ; set; } = "";

		public IWatch? Parent { get; set; }

		public string Path { get; set; } = "";

		public FieldType? Type { get; set; }

		public uint address;
		private SymbolSet _symbols;

		public TypeOverrideWatch(IWatch? parent, SymbolSet symbols)
		{
			Parent = parent;
			_symbols = symbols;
		}

		public IWatch Clone()
		{
			TypeOverrideWatch watch = new(Parent, _symbols);
			watch.Type = Type;
			watch.address = address;
			watch.Notes = Notes;
			watch.Path = Path;

			return watch;
		}

		public FieldType GetExpectedType()
		{
			if (Type == null)
				return _symbols.GetExpectedType(Path, Parent?.GetExpectedType());
			else
				return _symbols.GetExpectedType(Path, Type);
		}

		public static TypeOverrideWatch Load(BinaryReader stream, IWatch? parent, WatchDependencys deps)
		{
			int version = stream.ReadByte();
			if (version != 1) throw new InvalidDataException();

			string notes = stream.ReadString();
			uint address = stream.ReadUInt32();
			string typeName = stream.ReadString();
			string path = stream.ReadString();

			TypeOverrideWatch watch = new(parent, deps.symbols);
			watch.Notes = notes;
			watch.address = address;
			watch.Path = path;
			if (typeName.Length != 0)
				watch.Type = deps.typeLibrary.GetType(typeName) ?? throw new InvalidDataException();

			return watch;
		}

		public static TypeOverrideWatch Load(JsonObject json, IWatch? parent, WatchDependencys deps)
		{
			if (json.GetInt("watch_type") != WATCH_TYPE) throw new InvalidDataException("Incorrect watch type.");
			int version = (int?)json["version"] ?? 2;
			string typeName = json.GetString("type", "");

			TypeOverrideWatch watch = new(parent, deps.symbols);
			watch.Path = json.GetString("path", "");
			watch.Notes = json.GetString("notes", "");
			watch.address = json.GetUInt("address", 0);
			if (typeName.Length != 0)
				watch.Type = deps.typeLibrary.GetType(typeName) ?? throw new InvalidDataException();
			return watch;
		}

		public JsonObject ToJson()
		{
			JsonObject j = new();
			j["version"] = 2;
			j["watch_type"] = WATCH_TYPE;
			j["path"] = Path;
			j["notes"] = Notes;
			if (Type != null) j["type"] = Type.Name;
			if (address != 0) j["address"] = address;

			return j;
		}

		public void Save(BinaryWriter stream)
		{
			stream.Write(WATCH_TYPE);
			stream.Write((byte)1); // version

			stream.Write(Notes);
			stream.Write(address);
			stream.Write(Type?.Name ?? "");
			stream.Write(Path);
		}

		public ReadInfo Update(IMemoryApi memoryApi)
		{
			if (Parent != null)
			{
				ReadInfo info = Parent.LastRead;
				if (info.error != null)
					LastRead = info;
				else if (Type != null)
					LastRead = StructReader.Get(Path, memoryApi, info.address + address, Type);
				else
					LastRead = StructReader.Get(Path, memoryApi, info.address, info.type);
			}
			else if (Type != null)
				LastRead = StructReader.Get(Path, memoryApi, address, Type);
			else
				LastRead = StructReader.Get(Path, memoryApi, _symbols);

			return LastRead;
		}
	}
}
