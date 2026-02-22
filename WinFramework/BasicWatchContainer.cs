using System;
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

		public NW_Watch watch;

		public BasicWatchContainer(NW_Watch watch, IContainer parent) : base()
		{
			this.watch = watch;
			_memory = parent.Memory;
			_parent = parent;
		}

		public void UpdateWatches()
		{
			Text = $"{watch.Notes}: {watch.Read(_memory)}";
		}

		public void Save(BinaryWriter stream)
		{
			stream.Write(CONTAINER_TYPE);
			stream.Write((byte)1); // version

			watch.Save(stream);
			stream.Write(Top);
			stream.Write(Left);
		}

		public static BasicWatchContainer Load(BinaryReader stream, IContainer parent, ITypeLibrary typeLibrary, SymbolSet symbols)
		{
			int version = stream.ReadByte();
			if (version != 1) throw new InvalidDataException("Incorrect version for basic watch container.");

			NW_Watch watch = NW_Watch.Load(stream, typeLibrary, symbols);
			int top = stream.ReadInt32();
			int left = stream.ReadInt32();
			return new(watch, parent)
			{
				Top = top,
				Left = left,
			};
		}

		void IContainer.RemoveChild(IContainer child) => throw new InvalidOperationException("Basic watch container cannot have children");
	}
}
