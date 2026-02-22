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
			if (globalBase == null)
				return StructReader.Read(path, memoryApi, symbols!);
			else
				return StructReader.Read(path, memoryApi, globalBase.offset, globalBase.type);
		}

		public int GetAddress(IMemoryApi memoryApi)
		{
			if (globalBase == null)
				return StructReader.GetAddress(path, memoryApi, symbols!);
			else
				return StructReader.GetAddress(path, memoryApi, globalBase.offset, globalBase.type);
		}

		public void Save(BinaryWriter stream)
		{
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

		public static NW_Watch Load(BinaryReader stream, ITypeLibrary library, SymbolSet symbols)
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
	}
}
