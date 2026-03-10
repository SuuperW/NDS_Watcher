using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using System.Windows.Forms;

using BizHawk.Client.Common;

namespace NDS_Watcher.Layout
{
	internal interface IContainer
	{
		IReadOnlyList<ContainerAction> MenuActions { get; }

		IContainer? Parent { get; }

		Control TopControl { get; }

		IWatch? Watch { get; }

		void AddChild(IContainer child);

		IContainer Clone(IContainer newParent);

		IEnumerator<IContainer> GetEnumerator();

		void RemoveChild(IContainer child);

		JsonObject ToJson();

		void UpdateWatches(IMemoryApi memory);
	}

	internal class ContainerAction
	{
		public string Label { get; }

		private Action _action;
		public void Action() => _action();

		public ContainerAction(string text, Action action)
		{
			Label = text;
			_action = action;
		}
	}
}
