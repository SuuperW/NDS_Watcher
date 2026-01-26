using System.IO;
using BizHawk.Client.Common;

namespace NDS_Watcher
{
	public class NW_Watch : IWatch
	{
		public string path;
		public string Notes { get; set; } = "";

		public Field? globalBase;

		public SymbolSet? symbols;

		public NW_Watch(string path, Field staticField)
		{
			globalBase = staticField;
			this.path = path;
		}

		public NW_Watch(string path, SymbolSet symbols)
		{
			this.symbols = symbols;
			this.path = path;
		}

		public string Read(IMemoryApi memoryApi)
		{
			Field? gfield = globalBase;
			string readPath = path;
			if (gfield == null)
			{
				(string symbolName, readPath) = StructReader.GetFirstPathPartAndRemaining(path);
				gfield = symbols!.Get(symbolName);
				if (gfield == null)
					return $"Unknown symbol {symbolName}";
			}
			
			return StructReader.Read(readPath, memoryApi, gfield.offset, gfield.type);
		}

		public int GetAddress(IMemoryApi memoryApi)
		{
			Field? gfield = globalBase;
			string readPath = path;
			if (gfield == null)
			{
				(string symbolName, readPath) = StructReader.GetFirstPathPartAndRemaining(path);
				gfield = symbols!.Get(symbolName);
				if (gfield == null)
					return -1;
			}
			
			return StructReader.GetAddress(readPath, memoryApi, gfield.offset, gfield.type);
		}

		public void Save(BinaryWriter stream)
		{
			// type
			stream.Write((byte)1);
			// version
			stream.Write((byte)1);

			stream.Write(path);
			stream.Write(Notes);
			if (globalBase == null)
				stream.Write(false);
			else
			{
				stream.Write(true);
				globalBase.Save(stream);
			}
		}

		public static IWatch Load(BinaryReader stream, ITypeLibrary library, SymbolSet symbols)
		{
			int type = stream.ReadByte();
			if (type == 1)
				return LoadWithoutType(stream, library, symbols);
			else if (type == 2)
				return AllocationWatch.LoadWithoutType(stream);
			else
				throw new InvalidDataException();
		}

		public NW_Watch Clone()
		{
			if (globalBase != null)
			{
				return new NW_Watch(path, globalBase) { Notes = Notes };
			}
			else
			{
				return new NW_Watch(path, symbols!) { Notes = Notes };
			}
		}

		public static NW_Watch LoadWithoutType(BinaryReader stream, ITypeLibrary library, SymbolSet symbols)
		{
			int version = stream.ReadByte();
			if (version == 1)
			{
				string path = stream.ReadString();
				string notes = stream.ReadString();
				if (stream.ReadBoolean())
				{
					NW_Watch watch = new(path, Field.Load(stream, library));
					watch.Notes = notes;
					return watch;
				}
				else
				{
					NW_Watch watch = new(path, symbols);
					watch.Notes = notes;
					return watch;
				}
			}
			else
				throw new InvalidDataException();
		}
	}
}
