using System.Collections.Generic;
using System.Linq;
using BizHawk.Client.Common;
using BizHawk.Emulation.Common;

namespace NDS_Watcher
{
	internal class Breakpoint
	{
		private uint _address;
		public uint Address
		{
			get => _address;
			set
			{
				bool a = _active;
				if (a) Deactivate();
				_address = value;
				if (a) Activate();

			}
		}

		private uint _kind;
		public uint Kind
		{
			get => _kind;
			set
			{
				bool a = _active;
				if (a) Deactivate();
				_kind = value;
				if (a) Activate();
			}
		}

		private bool _active = false;
		public bool Active
		{
			get => _active;
			// cannot expose setter, because Activating before full initing and prop setting is invalid
		}

		public required IDebuggable core;
		public required IMemoryApi memory;

		private List<MemoryCallback> _callbacks = new();

		public const uint KIND_READ = 1;
		public const uint KIND_WRITE = 2;
		public const uint KIND_EXECUTE = 4;

		public List<StateCapture> captures = new();

		private uint? StateCaptureCallback(uint addr, uint val, uint flags, MemoryCallbackType type)
		{
			// capture the state
			uint[] registers = new uint[16];
			IDictionary<string, RegisterValue> rawRegistesr = core.GetCpuFlagsAndRegisters();
			for (int i = 0; i < registers.Length; i++)
				registers[i] = (uint)rawRegistesr["ARM9 r" + i].Value;
			
			int frame = -1;
			if (core is IEmulator emu) frame = emu.Frame;
			captures.Add(new(
				registers,
				memory.ReadByteRange(0, 0x4000, "Data TCM").ToArray(),
				frame: frame,
				cpuCycles: core.TotalExecutedCycles,
				breakpointType: type,
				breakpointAddress: Address));

			return null;
		}

		private MemoryCallback MakeCallback(MemoryCallbackType type, uint address)
		{
			return new(
				ProcessScope(null),
				type,
				"NW Hook",
				(a, v, f) => StateCaptureCallback(a, v, f, type),
				address,
				null);
		}

		public void Activate()
		{
			if (_active) return;
			_active = true;

			IMemoryCallbackSystem memCallbackImpl = core.MemoryCallbacks;

			if ((Kind & KIND_READ) != 0)
			{
				MemoryCallback callback = MakeCallback(MemoryCallbackType.Read, Address);
				memCallbackImpl.Add(callback);
				_callbacks.Add(callback);
			}
			if ((Kind & KIND_WRITE) != 0)
			{
				MemoryCallback callback = MakeCallback(MemoryCallbackType.Write, Address);
				memCallbackImpl.Add(callback);
				_callbacks.Add(callback);
			}
			if ((Kind & KIND_EXECUTE) != 0)
			{
				MemoryCallback callback = MakeCallback(MemoryCallbackType.Execute, Address);
				memCallbackImpl.Add(callback);
				_callbacks.Add(callback);
			}
		}

		public void Deactivate()
		{
			IMemoryCallbackSystem memCallbackImpl = core.MemoryCallbacks;
			foreach (MemoryCallback callback in _callbacks)
				memCallbackImpl.Remove(callback);
			_callbacks.Clear();

			_active = false;
		}

		private string ProcessScope(string? scope)
		{
			if (string.IsNullOrWhiteSpace(scope))
			{
				return core.MemoryCallbacks.AvailableScopes[0];
			}

			return scope!;
		}

		private static string[] BP_TYPE_NAMES = [ "none", "read", "write", "RW", "execute", "RE", "WE", "RWE" ];

		public string KindString() => BP_TYPE_NAMES[Kind];

		public static string KindString(uint kind) => BP_TYPE_NAMES[kind];

	}
}
