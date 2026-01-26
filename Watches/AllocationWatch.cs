using System.IO;

using BizHawk.Client.Common;

namespace NDS_Watcher
{
	internal class AllocationWatch : IWatch
	{
		public int memoryBlockAddress;

		public int AllocationHeader => memoryBlockAddress - 16;

		public string Notes { get; set; } = "";

		public AllocationWatch(int address)
		{
			memoryBlockAddress = address;
		}

		public string Read(IMemoryApi memoryApi)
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
			if (otherAlloc == 0) return $"Block at {memoryBlockAddress:X8} (unverified)";

			// Go to that allocation
			int addressOfPointer = otherAlloc + (useNext ? 12 : 8);
			// Read it's next pointer
			int thisAlloc = memoryApi.ReadS32(addressOfPointer, ARM9.Bus);
			// Check it matches us
			if (thisAlloc == AllocationHeader)
				return $"Allocated block at {memoryBlockAddress:X8}";
			else
				return $"De-allocated block at {memoryBlockAddress:X8}";
		}

		public int GetAddress(IMemoryApi memoryApi) => memoryBlockAddress;

		public void Save(BinaryWriter stream)
		{
			// type
			stream.Write((byte)2);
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
	}
}
