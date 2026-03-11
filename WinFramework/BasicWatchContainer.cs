using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

using BizHawk.Client.Common;

namespace NDS_Watcher.Layout
{
	internal class BasicWatchContainer : SelectableLabel, IContainer
	{
		public static int CONTAINER_TYPE = 1;

		private List<ContainerAction> _menuActions = new();
		public IReadOnlyList<ContainerAction> MenuActions => _menuActions;

		public Control TopControl => this;

		private IContainer _parent;
		IContainer? IContainer.Parent => _parent;

		public IWatch Watch { get; }

		public BasicWatchContainer(IWatch watch, IContainer parent) : base()
		{
			Watch = watch;
			_parent = parent;
		}

		public IContainer Clone(IContainer newParent)
		{
			IWatch newWatch = Watch.Clone();
			newWatch.Parent = newParent.Watch;
			return new BasicWatchContainer(newWatch, newParent)
			{
				Width = Width,
				Height = Height,
				Top = Top,
				Left = Left,
			};
		}

		private List<IContainer> _children = new();
		public IEnumerator<IContainer> GetEnumerator() => _children.GetEnumerator();

		public void UpdateWatches(IMemoryApi memory)
		{
			Text = $"{Watch.Notes}: {Watch.Update(memory).Read()}";
		}

		public void Save(BinaryWriter stream)
		{
			stream.Write(CONTAINER_TYPE);
			stream.Write((byte)1); // version

			Watch.Save(stream);
			stream.Write(Top);
			stream.Write(Left);
		}

		public static BasicWatchContainer Load(BinaryReader stream, IContainer parent, WatchDependencys deps)
		{
			int version = stream.ReadByte();
			if (version != 1) throw new InvalidDataException("Incorrect version for basic watch container.");

			IWatch watch = WatchLoader.Load(stream, parent.Watch, deps);
			int top = stream.ReadInt32();
			int left = stream.ReadInt32();
			return new(watch, parent)
			{
				Top = top,
				Left = left,
			};
		}

		void IContainer.AddChild(IContainer child) => throw new InvalidOperationException("Basic watch container cannot have children");
		void IContainer.RemoveChild(IContainer child) => throw new InvalidOperationException("Basic watch container cannot have children");
	}
}
