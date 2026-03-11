using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

using BizHawk.Client.Common;

namespace NDS_Watcher.Layout
{
	internal class WatchGroupContainer : GroupBox, IContainer
	{
		public static int CONTAINER_TYPE = 2;

		private List<ContainerAction> _menuActions = new();
		public IReadOnlyList<ContainerAction> MenuActions => _menuActions;

		public Control TopControl => this;

		private List<IContainer> _children = new();

		private IContainer _parent;
		IContainer? IContainer.Parent => _parent;

		public IWatch Watch { get; private set; }

		public WatchGroupContainer(IContainer parent, IWatch watch)
		{
			_parent = parent;
			Watch = watch;

			Width = 200;
			Height = 150;
		}

		public void AddChild(IContainer child)
		{
			_children.Add(child);
			Controls.Add(child.TopControl);
		}

		public WatchGroupContainer Clone(IContainer newParent)
		{
			WatchGroupContainer newContainer = new(newParent, Watch.Clone());
			newContainer.Width = Width;
			newContainer.Height = Height;
			newContainer.Top = Top;
			newContainer.Left = Left;
			newContainer.Text = Text;
			newContainer.Watch.Parent = newParent.Watch;

			foreach (IContainer child in _children)
			{
				IContainer cloned = child.Clone(newContainer);
				newContainer.AddChild(cloned);
			}

			return newContainer;
		}
		IContainer IContainer.Clone(IContainer newParent) => Clone(newParent);

		public IEnumerator<IContainer> GetEnumerator() => _children.GetEnumerator();

		public static WatchGroupContainer Load(BinaryReader stream, IContainer parent, WatchDependencys deps)
		{
			int version = stream.ReadByte();
			if (version < 1 && version > 2) throw new InvalidDataException();

			int top = stream.ReadInt32();
			int left = stream.ReadInt32();
			int width = stream.ReadInt32();
			int height = stream.ReadInt32();

			IWatch watch;
			if (version == 1)
			{
				string notes = stream.ReadString();
				uint address = stream.ReadUInt32();
				string typeName = stream.ReadString();
				string path = stream.ReadString();
				watch = new TypeOverrideWatch(parent.Watch, deps.symbols)
				{
					address = address,
					Notes = notes,
					Path = path,
				};
				if (typeName.Length != 0)
					(watch as TypeOverrideWatch)!.Type = deps.typeLibrary.GetType(typeName) ?? throw new InvalidDataException();
			}
			else //if (version == 2)
			{
				watch = WatchLoader.Load(stream, parent.Watch, deps);
			}

			WatchGroupContainer container = new(parent, watch);
			container.Top = top;
			container.Left = left;
			container.Width = width;
			container.Height = height;

			int childrenCount = stream.ReadInt32();
			for (int i = 0; i < childrenCount; i++)
			{
				IContainer child = UserLayoutForm.LoadContainer(stream, container, deps);
				container.AddChild(child);
			}

			return container;
		}

		public void RemoveChild(IContainer child)
		{
			_children.Remove(child);
			Controls.Remove(child.TopControl);
		}

		public void Save(BinaryWriter stream)
		{
			stream.Write(CONTAINER_TYPE);
			stream.Write((byte)2); // version

			// box
			stream.Write(Top);
			stream.Write(Left);
			stream.Write(Width);
			stream.Write(Height);

			// watch
			Watch.Save(stream);

			// children
			stream.Write(_children.Count);
			foreach (IContainer child in _children)
				child.Save(stream);
		}

		public void UpdateWatches(IMemoryApi memory)
		{
			Watch.Update(memory);
			if (Text != Watch.Notes) Text = Watch.Notes;
			foreach (IContainer c in _children)
				c.UpdateWatches(memory);
		}
	}
}
