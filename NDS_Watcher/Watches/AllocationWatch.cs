using System.IO;
using System.Text.Json.Nodes;

using BizHawk.Client.Common;

using LibNW;

namespace NDS_Watcher
{
	internal class AllocationWatch : IWatch
	{
		public static int WATCH_TYPE = 3;

		public int memoryBlockAddress;

		public int AllocationHeader => memoryBlockAddress - 16;

		public IWatch? Parent { get => null; set { } }

		public string Notes { get; set; } = "";

		public ReadInfo LastRead { get; private set; } = new("unread");

		public AllocationWatch(int address)
		{
			memoryBlockAddress = address;
		}

		public ReadInfo Update(IMemoryApi memoryApi)
		{
			// read the previous pointer (or the next, if prev is null)
			int otherAlloc = memoryApi.ReadS32(AllocationHeader + 8, ARM9.Bus);
			bool useNext = false;
			if (otherAlloc == 0)
			{
				useNext = true;
				otherAlloc = memoryApi.ReadS32(AllocationHeader + 12, ARM9.Bus);
			}
			// (if both null, we cannot verify)
			if (otherAlloc == 0) return LastRead = new($"Block at {memoryBlockAddress:X8} (unverified)");

			// Go to that allocation
			int addressOfPointer = otherAlloc + (useNext ? 12 : 8);
			// Read it's next pointer
			int thisAlloc = memoryApi.ReadS32(addressOfPointer, ARM9.Bus);
			// Check it matches us
			if (thisAlloc == AllocationHeader)
				return LastRead = new($"Allocated block at {memoryBlockAddress:X8}");
			else
				return LastRead = new($"De-allocated block at {memoryBlockAddress:X8}");
		}

		public int GetAddress(IMemoryApi memoryApi) => memoryBlockAddress;

		public FieldType GetExpectedType() => Primitive_Void.Instance; // eh

		public JsonObject ToJson()
		{
			JsonObject j = new();
			j["version"] = 2;
			j["watch_type"] = WATCH_TYPE;
			j["address"] = memoryBlockAddress;

			return j;
		}

		public void Save(BinaryWriter stream)
		{
			// type
			stream.Write(WATCH_TYPE);
			// version
			stream.Write((byte)1);
			// data
			stream.Write(memoryBlockAddress);
			stream.Write(Notes);
		}

		public static AllocationWatch LoadWithoutType(BinaryReader stream)
		{
			int version = stream.ReadByte();
			if (version == 1)
			{
				return new(stream.ReadInt32()) { Notes = stream.ReadString() };
			}
			else
				throw new InvalidDataException();
		}

		public static AllocationWatch Load(JsonObject json)
		{
			if (json.GetInt("watch_type") != WATCH_TYPE) throw new InvalidDataException("Incorrect watch type.");
			int version = json.GetInt("version", 2);
			int address = json.GetInt("address");
			return new(address);
		}

		public IWatch Clone()
		{
			return new AllocationWatch(memoryBlockAddress);
		}
	}
}
