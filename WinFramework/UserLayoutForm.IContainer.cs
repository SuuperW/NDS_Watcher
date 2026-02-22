using System.IO;
using System.Windows.Forms;

namespace NDS_Watcher.Layout
{
	internal partial class UserLayoutForm
	{
		public Control TopControl => this;

		IContainer? IContainer.Parent => null;

		public void UpdateWatches()
		{
			for (int i = 0; i < _topLevelWatchContainers.Count; i++)
			{
				_topLevelWatchContainers[i].UpdateWatches();
			}

		}

		public void RemoveChild(IContainer child)
		{
			Controls.Remove(child.TopControl);
			_topLevelWatchContainers.Remove(child);
		}

		public void Save(BinaryWriter stream)
		{
			// version
			stream.Write((byte)2);

			stream.Write(ClientSize.Width);
			stream.Write(ClientSize.Height);
			stream.Write(_topLevelWatchContainers.Count);
			for (int i = 0; i < _topLevelWatchContainers.Count; i++)
			{
				_topLevelWatchContainers[i].Save(stream);
			}
		}
	}
}
