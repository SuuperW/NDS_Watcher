using System.IO;
using System.Text.Json.Nodes;

using BizHawk.Client.Common;

using LibNW;

namespace NDS_Watcher
{
	public interface IWatch
	{
		ReadInfo LastRead { get; }

		string Notes { get; set; }

		IWatch? Parent { get; set; }

		IWatch Clone();

		FieldType GetExpectedType();

		JsonObject ToJson();

		ReadInfo Update(IMemoryApi memoryApi);

		void Save(BinaryWriter stream);
	}

	public interface IPathedWatch : IWatch
	{
		string Path { get; }
	}
}
