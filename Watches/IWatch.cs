using System.IO;

using BizHawk.Client.Common;

namespace NDS_Watcher
{
	public interface IWatch
	{
		string Notes { get; }

		string Read(IMemoryApi memoryApi);

		int GetAddress(IMemoryApi memoryApi);

		void Save(BinaryWriter stream);
	}
}
