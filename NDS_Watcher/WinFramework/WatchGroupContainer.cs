using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using System.Windows.Forms;

using BizHawk.Client.Common;

namespace NDS_Watcher.Layout
{
	internal class WatchGroupContainer : GroupBox, IContainer
	{
		public const int CONTAINER_TYPE = 2;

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

		public static WatchGroupContainer Load(JsonObject json, IContainer parent, WatchDependencys deps)
		{
			if (json.GetInt("container_type") != CONTAINER_TYPE) throw new InvalidDataException("Incorrect container type.");
			int version = json.GetInt("version", 3);

			IWatch watch = WatchLoader.Load(json.GetObject("watch"), parent.Watch, deps);
			WatchGroupContainer container = new(parent, watch);
			container.Left = json.GetInt("x", 0);
			container.Top = json.GetInt("y", 0);
			container.Width = json.GetInt("width", container.Width);
			container.Height = json.GetInt("height", container.Height);

			JsonArray jChildren = json.GetArray("children");
			for (int i = 0; i < jChildren.Count; i++)
			{
				IContainer child = UserLayoutForm.LoadContainer(jChildren[i]!.EnsureObject(), container, deps);
				container.AddChild(child);
			}

			return container;
		}

		public void RemoveChild(IContainer child)
		{
			_children.Remove(child);
			Controls.Remove(child.TopControl);
		}

		public JsonObject ToJson()
		{
			JsonObject j = new();
			j["container_type"] = CONTAINER_TYPE;
			j["version"] = 3;
			j["x"] = Left;
			j["y"] = Top;
			j["width"] = Width;
			j["height"] = Height;
			j["watch"] = Watch.ToJson();

			JsonArray jChildren = new();
			foreach (IContainer child in _children)
				jChildren.Add(child.ToJson());
			j["children"] = jChildren;

			return j;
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
