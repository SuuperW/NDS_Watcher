using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

using BizHawk.Client.Common;

namespace NDS_Watcher.Layout
{
	internal partial class UserLayoutForm
	{
		public Control TopControl => this;

		IContainer? IContainer.Parent => null;

		IWatch? IContainer.Watch => null;

		private void SetContainerPropertys(Control control)
		{
			control.MouseDown += Container_MouseDown;
			control.MouseUp += Container_MouseUp;
			control.MouseMove += Container_MouseMove;
			control.DoubleClick += Container_DoubleClick;

			control.ContextMenu = _rightClickMenu;
		}

		void IContainer.AddChild(IContainer container) => AddChild(container);
		public void AddChild(IContainer container, bool recursive = false)
		{
			_topLevelWatchContainers.Add(container);

			Control control = container.TopControl;
			Controls.Add(control);

			SetContainerPropertys(control);
			if (!recursive) return;

			void SetContainerPropertysRecursive(IContainer container)
			{
				foreach (IContainer child in container)
				{
					SetContainerPropertys(child.TopControl);
					SetContainerPropertysRecursive(child);
				}
			}
			SetContainerPropertysRecursive(container);
		}

		public void AddChild(IContainer container, IContainer toParent)
		{
			toParent.AddChild(container);
			if (toParent != this)
				SetContainerPropertys(container.TopControl);
		}

		public IEnumerator<IContainer> GetEnumerator() => _topLevelWatchContainers.GetEnumerator();

		public void UpdateWatches(IMemoryApi memory)
		{
			for (int i = 0; i < _topLevelWatchContainers.Count; i++)
			{
				_topLevelWatchContainers[i].UpdateWatches(memory);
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
