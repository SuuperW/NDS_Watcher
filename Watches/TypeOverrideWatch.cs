using System;
using System.IO;

using BizHawk.Client.Common;

using NDS_Watcher.Layout;

namespace NDS_Watcher
{
	internal class TypeOverrideWatch : IWatch
	{
		public static int WATCH_TYPE = 2;

		private FieldType _expectedType = Primitive_Void.Instance;
		public FieldType ExpectedType => _expectedType;

		public ReadInfo LastRead { get; private set; } = new("unread");

		public string Notes { get ; set; } = "";

		private IWatch? _parentWatch;
		IWatch? IWatch.Parent => _parentWatch;

		private string _path = "";
		public string Path
		{
			get => _path;
			set
			{
				_path = value;
				UpdateExpectedType();
			}
		}

		private FieldType? _type;
		public FieldType? Type
		{
			get => _type;
			set
			{
				_type = value;
				UpdateExpectedType();
			}
		}

		public uint address;
		private SymbolSet _symbols;

		public TypeOverrideWatch(IWatch? parent, SymbolSet symbols)
		{
			_parentWatch = parent;
			_symbols = symbols;
		}

		public IWatch Clone()
		{
			TypeOverrideWatch watch = new(_parentWatch, _symbols);
			watch._type = _type;
			watch.address = address;
			watch.Notes = Notes;
			watch._path = _path;
			watch.UpdateExpectedType();

			return watch;
		}

		public static TypeOverrideWatch Load(BinaryReader stream, IWatch? parent, DepsForLoad deps)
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
			watch._path = path;
			if (typeName.Length != 0)
				watch._type = deps.typeLibrary.GetType(typeName) ?? throw new InvalidDataException();
			watch.UpdateExpectedType();

			return watch;
		}

		public void Save(BinaryWriter stream)
		{
			stream.Write(WATCH_TYPE);
			stream.Write((byte)1); // version

			stream.Write(Notes);
			stream.Write(address);
			stream.Write(_type?.Name ?? "");
			stream.Write(_path);
		}

		public ReadInfo Update(IMemoryApi memoryApi)
		{
			if (_parentWatch != null)
			{
				ReadInfo info = _parentWatch.LastRead;
				if (info.error != null)
					LastRead = info;
				else if (_type != null)
					LastRead = StructReader.Get(_path, memoryApi, info.address + address, _type);
				else
					LastRead = StructReader.Get(_path, memoryApi, info.address, info.type);
			}
			else if (_type != null)
				LastRead = StructReader.Get(_path, memoryApi, address, _type);
			else
				LastRead = StructReader.Get(_path, memoryApi, _symbols);

			return LastRead;
		}

		private void UpdateExpectedType()
		{
			if (_type == null)
				_expectedType = _symbols.GetExpectedType(_path, _parentWatch?.ExpectedType);
			else
				_expectedType = _symbols.GetExpectedType(_path, _type);
		}
	}
}
