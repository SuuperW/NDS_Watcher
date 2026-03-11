using System;
using System.IO;

using NDS_Watcher.Layout;

namespace NDS_Watcher
{
	internal static class WatchLoader
	{
		public static IWatch Load(BinaryReader stream, IWatch? parent, WatchDependencys deps)
		{
			int type = stream.ReadInt32();
			if (type == NW_Watch.WATCH_TYPE)
				return NW_Watch.Load(stream, parent, deps.symbols);
			else if (type == TypeOverrideWatch.WATCH_TYPE)
				return TypeOverrideWatch.Load(stream, parent, deps);
			else if (type == AllocationWatch.WATCH_TYPE)
				return AllocationWatch.LoadWithoutType(stream);
			else
				throw new InvalidDataException("Invalid watch type");
		}
	}
}
