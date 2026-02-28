using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

using BizHawk.Client.Common;

namespace NDS_Watcher.Layout
{
	internal interface IContainer
	{
		IMemoryApi Memory { get; }
		
		IContainer? Parent { get; }

		Control TopControl { get; }

		IWatch? Watch { get; }

		void AddChild(IContainer child);

		IContainer Clone();

		IEnumerator<IContainer> GetEnumerator();

		void RemoveChild(IContainer child);

		void Save(BinaryWriter stream);

		void UpdateWatches();
	}

	internal interface IAddressableContainer : IContainer
	{
		int GetAddress();
	}
}
