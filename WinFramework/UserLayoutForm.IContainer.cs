using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

using BizHawk.Client.Common;

namespace NDS_Watcher.Layout
{
	internal partial class UserLayoutForm
	{
		private List<ContainerAction> _menuActions = new();
		public IReadOnlyList<ContainerAction> MenuActions => _menuActions;

		public Control TopControl => this;

		IContainer? IContainer.Parent => null;

		IWatch? IContainer.Watch => null;

		private void SetContainerPropertys(IContainer container)
		{
			Control control = container.TopControl;
			control.MouseDown += Container_MouseDown;
			control.MouseUp += Container_MouseUp;
			control.MouseMove += Container_MouseMove;
			control.DoubleClick += Container_DoubleClick;

			control.ContextMenu = _rightClickMenu;
		}

		public void AddChild(IContainer container)
		{
			if (container.Parent == this)
			{
				if (_topLevelWatchContainers.Contains(container)) throw new Exception("Don't re-add containers!");
				_topLevelWatchContainers.Add(container);
				Controls.Add(container.TopControl);
			}
			else if (container.Parent == null)
				throw new Exception("Attempted to add a container with no parent.");
			else
				container.Parent.AddChild(container);

			SetContainerPropertys(container);

			void SetContainerPropertysRecursive(IContainer container)
			{
				foreach (IContainer child in container)
				{
					SetContainerPropertys(child);
					SetContainerPropertysRecursive(child);
				}
			}
			SetContainerPropertysRecursive(container);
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
