using System.IO;

using BizHawk.Client.Common;

namespace NDS_Watcher
{
	public interface IWatch
	{
		FieldType ExpectedType { get; }

		ReadInfo LastRead { get; }

		string Notes { get; set; }

		IWatch? Parent { get; }

		IWatch Clone();

		ReadInfo Update(IMemoryApi memoryApi);

		void Save(BinaryWriter stream);
	}
}
