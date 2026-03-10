using System.IO;

using BizHawk.Client.Common;

namespace NDS_Watcher
{
	public interface IWatch
	{
		ReadInfo LastRead { get; }

		string Notes { get; set; }

		IWatch? Parent { get; set; }

		IWatch Clone();

		FieldType GetExpectedType();

		ReadInfo Update(IMemoryApi memoryApi);

		void Save(BinaryWriter stream);
	}

	public interface IPathedWatch : IWatch
	{
		string Path { get; }
	}
}
