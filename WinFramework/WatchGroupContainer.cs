using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Policy;
using System.Windows.Forms;

using BizHawk.Client.Common;

namespace NDS_Watcher.Layout
{
	internal class WatchGroupContainer : GroupBox, IContainer, IWatch
	{
		public static int CONTAINER_TYPE = 2;
		public static int WATCH_TYPE = 2;

		public Control TopControl => this;

		private IContainer _parent;
		IContainer? IContainer.Parent => _parent;

		private IMemoryApi _memory;
		IMemoryApi IContainer.Memory => _memory;

		private IWatch? _parentWatch;
		IWatch? IWatch.Parent => _parentWatch;

		private List<IContainer> _children = new();

		private FieldType _expectedType = Primitive_Void.Instance;
		public FieldType ExpectedType => _expectedType;

		private string _path = "";
		public string Path
		{
			get => _path;
			set
			{
				_path = value;
				UpdateExpectedType();
			}
		}

		public uint address;
		private FieldType? _type;
		public FieldType? Type
		{
			get => _type;
			set
			{
				_type = value;
				UpdateExpectedType();
			}
		}

		private SymbolSet _symbols;

		public ReadInfo LastRead { get; private set; } = new("unread");

		private string _notes = "";
		public string Notes
		{
			get => _notes;
			set
			{
				_notes = value;
				Text = value;
			}
		}

		public WatchGroupContainer(IContainer parent, SymbolSet symbols)
		{
			_parent = parent;
			_parentWatch = parent as IWatch;
			_memory = parent.Memory;
			_symbols = symbols;

			Width = 200;
			Height = 150;
		}

		public void AddChild(IContainer child)
		{
			_children.Add(child);
			Controls.Add(child.TopControl);
		}

		public WatchGroupContainer Clone()
		{
			WatchGroupContainer newWatch = new(_parent, _symbols);
			newWatch.address = address;
			newWatch._type = _type;
			newWatch._path = _path;
			newWatch.Notes = Notes;
			newWatch.Width = Width;
			newWatch.Height = Height;
			newWatch.UpdateExpectedType();

			foreach (IContainer child in _children)
				newWatch.AddChild(child.Clone());

			return newWatch;
		}
		IWatch IWatch.Clone() => Clone();
		IContainer IContainer.Clone() => Clone();

		public IEnumerator<IContainer> GetEnumerator() => _children.GetEnumerator();

		public static WatchGroupContainer Load(BinaryReader stream, IContainer parent, DepsForLoad deps)
		{
			int version = stream.ReadByte();
			if (version != 1) throw new InvalidDataException();

			int top = stream.ReadInt32();
			int left = stream.ReadInt32();
			int width = stream.ReadInt32();
			int height = stream.ReadInt32();
			string notes = stream.ReadString();

			uint address = stream.ReadUInt32();
			string typeName = stream.ReadString();
			string path = stream.ReadString();

			int childrenCount = stream.ReadInt32();

			WatchGroupContainer container = new(parent, deps.symbols);
			container.Top = top;
			container.Left = left;
			container.Width = width;
			container.Height = height;
			container.Notes = notes;
			container.address = address;
			container._path = path;
			if (typeName.Length != 0)
				container._type = deps.typeLibrary.GetType(typeName) ?? throw new InvalidDataException();
			container.UpdateExpectedType();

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
			stream.Write((byte)1); // version

			// box
			stream.Write(Top);
			stream.Write(Left);
			stream.Write(Width);
			stream.Write(Height);
			stream.Write(Notes);

			// watch
			stream.Write(address);
			stream.Write(_type?.Name ?? "");
			stream.Write(_path);

			// children
			stream.Write(_children.Count);
			foreach (IContainer child in _children)
				child.Save(stream);
		}

		public ReadInfo Update(IMemoryApi memoryApi)
		{
			if (_type != null)
				LastRead = StructReader.Get(_path, memoryApi, address, _type);
			else if (_parent is IWatch parentWatch)
			{
				ReadInfo info = parentWatch.LastRead;
				if (info.error != null)
					LastRead = info;
				else
					LastRead = StructReader.Get(_path, memoryApi, info.address, info.type);
			}
			else
				LastRead = StructReader.Get(_path, memoryApi, _symbols);

			return LastRead;
		}

		private void UpdateExpectedType()
		{
			if (_type == null)
				_expectedType = _symbols.GetExpectedType(_path, _parentWatch?.ExpectedType);
			else
				_expectedType = _symbols.GetExpectedType(_path, _type);
		}

		public void UpdateWatches()
		{
			Update(_memory);
			foreach (IContainer c in _children)
				c.UpdateWatches();
		}
	}
}
