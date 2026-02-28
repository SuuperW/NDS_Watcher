using System.IO;
using System.Windows.Forms;

using BizHawk.Client.Common;

namespace NDS_Watcher.Layout
{
	internal interface IContainer
	{
		Control TopControl { get; }

		IContainer? Parent { get; }

		IMemoryApi Memory { get; }
		
		void AddChild(IContainer child);

		IContainer Clone();

		void UpdateWatches();

		void RemoveChild(IContainer child);

		void Save(BinaryWriter stream);
	}

	internal interface IAddressableContainer : IContainer
	{
		int GetAddress();
	}
}
