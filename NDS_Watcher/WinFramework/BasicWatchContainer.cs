using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using System.Windows.Forms;

using BizHawk.Client.Common;

namespace NDS_Watcher.Layout
{
	internal class BasicWatchContainer : SelectableLabel, IContainer
	{
		public const int CONTAINER_TYPE = 1;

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

		public JsonObject ToJson()
		{
			JsonObject j = new();
			j["container_type"] = CONTAINER_TYPE;
			j["version"] = 2;
			j["x"] = Left;
			j["y"] = Top;
			j["watch"] = Watch.ToJson();

			return j;
		}

		public static BasicWatchContainer Load(JsonObject json, IContainer parent, WatchDependencys deps)
		{
			if (json.GetInt("container_type") != CONTAINER_TYPE) throw new InvalidDataException("Incorrect container type.");
			int version = json.GetInt("version", 2);

			IWatch watch = WatchLoader.Load(json.GetObject("watch"), parent.Watch, deps);
			return new(watch, parent)
			{
				Left = json.GetInt("x"),
				Top = json.GetInt("y"),
			};
		}

		void IContainer.AddChild(IContainer child) => throw new InvalidOperationException("Basic watch container cannot have children");
		void IContainer.RemoveChild(IContainer child) => throw new InvalidOperationException("Basic watch container cannot have children");
	}
}
