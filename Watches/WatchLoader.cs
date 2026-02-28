using System;
using System.IO;
using NDS_Watcher.Layout;

namespace NDS_Watcher
{
	internal static class WatchLoader
	{
		public static IWatch Load(BinaryReader stream, IWatch? parent, ITypeLibrary library, SymbolSet symbols)
		{
			int type = stream.ReadInt32();
			if (type == NW_Watch.WATCH_TYPE)
				return NW_Watch.Load(stream, parent, symbols);
			else if (type == WatchGroupContainer.WATCH_TYPE)
				throw new InvalidOperationException("Group watches should be instantiated as containers.");
			else if (type == AllocationWatch.WATCH_TYPE)
				return AllocationWatch.LoadWithoutType(stream);
			else
				throw new InvalidDataException("Invalid watch type");
		}
	}
}
