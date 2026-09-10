using LibNW;

namespace NDS_Watcher.Layout
{
	public partial class UserLayoutForm
	{
		public string ReadPath(string path)
		{
			return StructReader.Get(path, _deps.Memory, _deps.symbols).Read();
		}
		public uint GetAddress(string path)
		{
			ReadInfo info = StructReader.Get(path, _deps.Memory, _deps.symbols);
			if (info.error != null)
				return uint.MaxValue;
			else
				return info.address;
		}

		public void SetVisible(bool value)
		{
			if (value) this.Show();
			else this.Hide();
		}
	}
}
