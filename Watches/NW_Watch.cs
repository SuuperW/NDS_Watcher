using System.IO;

using BizHawk.Client.Common;

namespace NDS_Watcher
{
	public class NW_Watch : IWatch
	{
		public static int WATCH_TYPE = 1;

		private FieldType _expectedType = Primitive_Void.Instance;
		public FieldType ExpectedType => _expectedType;

		private string _path = "";
		public string Path
		{
			get => _path;
			set
			{
				_path = value;
				_expectedType = _symbols.GetExpectedType(_path, Parent?.ExpectedType);
			}
		}

		public string Notes { get; set; } = "";

		public IWatch? Parent { get; }

		private SymbolSet _symbols;

		public ReadInfo LastRead { get; private set; } = new("unread");

		public NW_Watch(string path, SymbolSet symbols, IWatch? watchBase = null)
		{
			_symbols = symbols;
			Parent = watchBase;
			// Settings Path reads Parent and _symbols
			Path = path;
		}

		public ReadInfo Update(IMemoryApi memoryApi)
		{
			if (Parent == null)
				return StructReader.Get(_path, memoryApi, _symbols);

			ReadInfo parentRead = Parent.LastRead;
			if (parentRead.error != null)
				return parentRead;
			
			LastRead = StructReader.Get(_path, memoryApi, parentRead.address, parentRead.type);
			return LastRead;
		}

		public void Save(BinaryWriter stream)
		{
			stream.Write(WATCH_TYPE);
			// version
			stream.Write((byte)2);

			stream.Write(_path);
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

		public IWatch Clone()
		{
			return new NW_Watch(_path, _symbols, Parent)
			{
				Notes = Notes,
				LastRead = LastRead,
			};
		}
	}
}
