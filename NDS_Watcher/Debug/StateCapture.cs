using System.IO;
using BizHawk.Emulation.Common;

namespace NDS_Watcher
{
	internal record class StateCapture(
		uint[] registers,
		byte[] stack,
		int frame,
		long cpuCycles,
		MemoryCallbackType breakpointType,
		uint breakpointAddress)
	{
		public void SaveAs(string filename)
		{
			using FileStream fs = File.OpenWrite(filename);
			using TextWriter writer = new StreamWriter(fs);
			writer.NewLine = "\r";
			for (int i = 0; i < registers.Length; i++)
				writer.WriteLine($"r{i}: {registers[i].ToString("X").PadLeft(8, '0')}");
			for (int i = 0; i < stack.Length; i += 0x10)
			{
				for (int j = 0; j < 0x10 - 1; j++)
				{
					writer.Write(stack[i + j].ToString("X").PadLeft(2, '0'));
					writer.Write(' ');
				}
				writer.Write(stack[i + 0x10 - 1].ToString("X").PadLeft(2, '0'));
				writer.Write('\r');
			}
		}
	}
}
