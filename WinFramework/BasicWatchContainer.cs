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

		public Control TopControl => this;

		private IContainer _parent;
		IContainer? IContainer.Parent => _parent;

		private IMemoryApi _memory;
		public IMemoryApi Memory => _memory;

		public IWatch watch;

		public BasicWatchContainer(IWatch watch, IContainer parent) : base()
		{
			this.watch = watch;
			_memory = parent.Memory;
			_parent = parent;
		}

		public IContainer Clone()
		{
			return new BasicWatchContainer(watch.Clone(), _parent)
			{
				Width = Width,
				Height = Height,
			};
		}

		private List<IContainer> _children = new();
		public IEnumerator<IContainer> GetEnumerator() => _children.GetEnumerator();

		public void UpdateWatches()
		{
			Text = $"{watch.Notes}: {watch.Update(_memory).Read()}";
		}

		public void Save(BinaryWriter stream)
		{
			stream.Write(CONTAINER_TYPE);
			stream.Write((byte)1); // version

			watch.Save(stream);
			stream.Write(Top);
			stream.Write(Left);
		}

		public static BasicWatchContainer Load(BinaryReader stream, IContainer parent, DepsForLoad deps)
		{
			int version = stream.ReadByte();
			if (version != 1) throw new InvalidDataException("Incorrect version for basic watch container.");

			IWatch watch = WatchLoader.Load(stream, parent as IWatch, deps.typeLibrary, deps.symbols);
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
