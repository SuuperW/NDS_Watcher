using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Forms;

using BizHawk.Client.Common;

using LibNW;

namespace NDS_Watcher.Layout
{
	public partial class UserLayoutForm
	{
		private WatchDependencys _deps;

		private List<IContainer> _topLevelWatchContainers = new();
		private IContainer? _rightClickedContainer;

		private string? filename;

		private List<string> _currentLibraries = [];

		private JsonSerializerOptions jsonOptions = new()
		{
			AllowTrailingCommas = true,
			IndentCharacter = '\t',
			IndentSize = 1,
			WriteIndented = true,
		};

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
		public UserLayoutForm(UserLayoutForm primaryWindow)
#pragma warning restore CS8618
		{
			_primaryWindow = primaryWindow;
			_deps = new(_primaryWindow)
			{
				symbols = new(),
				typeLibrary = new MultiTypeLibrary(),
			};

			SuspendLayout();
			InitializeControls();
			ResumeLayout();

			this.FormClosed += UserLayoutForm_FormClosed;
		}

		private void UserLayoutForm_FormClosed(object sender, FormClosedEventArgs e)
		{
			if (_primaryWindow.IsDisposed) return;
			if (!_primaryWindow._ulfs.Contains(this))
			{
				if (!_hidden) throw new Exception("???");
				else return;
			}
			
			// Close before removing, so it can see this form as the last layout.
			if (_primaryWindow._ulfs.Count == 1)
				_primaryWindow.CloseTool();
			_primaryWindow._ulfs.Remove(this);
		}

		private void AddWindow(UserLayoutForm ulf)
		{
			_primaryWindow._ulfs.Add(ulf);
			ulf.FormClosed += (s, e) => _primaryWindow._ulfs.Remove(ulf);
		}

		private void ClearRightClickContainer() => _rightClickedContainer = null;

		public IContainer Clone(IContainer newParent)
		{
			// ??? Not sure if this is a thing that'll ever get used.
			UserLayoutForm form = new(_primaryWindow);
			JsonObject json = ToJson();
			form.LoadLayout(json);
			AddWindow(form);

			return form;
		}

		private void ContainerCreatedManually(IContainer container)
		{
			AddChild(container);
			BeginDrag(container);
			UpdateWatches(_deps.Memory);
			if (container.TopControl.Top == 0)
				container.TopControl.Location = new(20, 20);
			container.TopControl.BringToFront();
		}

		private string GetWatchAddress(IWatch watch)
		{
			return watch.LastRead.error == null ? watch.LastRead.address.ToString("X8") : "null";
		}

		public static IContainer LoadContainer(JsonObject json, IContainer parent, WatchDependencys deps)
		{
			int containerType = json.GetInt("container_type");
			IContainer? container = null;
			if (containerType == BasicWatchContainer.CONTAINER_TYPE)
				container = BasicWatchContainer.Load(json, parent, deps);
			else if (containerType == WatchGroupContainer.CONTAINER_TYPE)
				container = WatchGroupContainer.Load(json, parent, deps);
			else if (containerType == WatchListContainer.CONTAINER_TYPE)
				container = WatchListContainer.Load(json, parent, deps);

			if (container == null)
				throw new InvalidDataException("Unknown container type");
			
			return container;
		}

		private void LoadLayout(string path)
		{
			string jsonStr = File.ReadAllText(path);
			JsonObject json = JsonNode.Parse(jsonStr)?.AsObject() ?? throw new Exception("Invalid json");
			LoadLayout(json);

			Settings.RecentUserLayouts.Add(path);
			filename = path;
		}

		private void LoadLayout(JsonObject json)
		{
			if (json.GetInt("container_type") != CONTAINER_TYPE) throw new InvalidDataException("Incorrect container type.");
			int version = json.GetInt("version", 3);

			while (_topLevelWatchContainers.Count > 0)
				RemoveChild(_topLevelWatchContainers[_topLevelWatchContainers.Count - 1]);

			ClientSize = new(json.GetInt("width", ClientSize.Width), json.GetInt("height", ClientSize.Height));

			_typeLibrary.libraries.Clear();
			_currentLibraries.Clear();
			_deps.symbols = new();
			foreach (string library in json.GetArray<string>("librarys", true))
				LoadLibrary(library);

			JsonArray jChildren = json.GetArray("children");
			for (int i = 0; i < jChildren.Count; i++)
			{
				IContainer child = LoadContainer(jChildren[i]!.EnsureObject(), this, _deps);
				AddChild(child);
			}
		}

		private void LoadLibrary(string path)
		{
			_typeLibrary.libraries.Add(new(path));

			_currentLibraries.Add(path);

			string symbolsPath = Path.Combine(path, "symbols.txt");
			if (File.Exists(symbolsPath))
				LoadSymbols(symbolsPath);
			else
			{
				symbolsPath = Path.Combine(path, "symbols");
				if (Directory.Exists(symbolsPath))
				{
					foreach (string spath in Directory.GetFiles(symbolsPath, "*", SearchOption.AllDirectories))
						LoadSymbols(spath);
				}
			}

			UpdateUIAfterLibraryLoad();
		}

		private void LoadSymbols(string path)
		{
			string[] fileContents = File.ReadAllLines(path);
			foreach (string line in fileContents)
			{
				if (string.IsNullOrWhiteSpace(line)) continue;
				string trimmed = line.Trim();

				string[] parts = trimmed.Split(' ');
				if (parts.Length != 3) throw new Exception($"Invalid symbol line: {trimmed}");

				if (parts[0].StartsWith("0x")) parts[0] = parts[0].Substring(2);
				uint address = Convert.ToUInt32(parts[0], 16);

				FieldType type = _typeLibrary.GetType(parts[2]) ?? throw new Exception($"Unknown type {parts[2]}");
				_deps.symbols.Add(parts[1], new Field() {
					name = parts[1],
					offset = address,
					type = type
				});
			}
		}

		private void Save(string path)
		{
			JsonObject json = ToJson();
			File.WriteAllText(path, json.ToJsonString(jsonOptions));

			filename = path;
			Settings.RecentUserLayouts.Add(path);
		}

		private IContainer GetContainerParent()
		{
			IContainer parent = this;
			if (_rightClickedContainer is WatchGroupContainer groupContainer)
				parent = groupContainer;
			return parent;
		}

		private void EditWatch(IWatch watch)
		{
			NW_WatchEditor editor = new(_deps, watch);
			if (editor.ShowDialog() == DialogResult.OK)
				UpdateWatches(_deps.Memory);
		}

		private IContainer? _draggedContainer;
		private Point _lastMouse;
		private Action<Point>? _mouseMoveAction;
		/// <summary>
		/// Mouse position isn't tracked while mousing over the context menu.
		/// So skip the first move after closing, to avoid weird jumps.
		/// </summary>
		private bool _firstMove;

		private void DoDrag(Point newPosition)
		{
			if (_draggedContainer == null) return;
			if (_firstMove)
			{
				_firstMove = false;
				return;
			}

			Point delta = new(newPosition.X - _lastMouse.X, newPosition.Y - _lastMouse.Y);
			Control draggedControl = _draggedContainer.TopControl;
			draggedControl.Top += delta.Y;
			draggedControl.Left += delta.X;

			if (draggedControl.Top < _mainToolStrip.Bottom) draggedControl.Top = _mainToolStrip.Bottom;
			if (draggedControl.Left < 0) draggedControl.Left = 0;
			Size clientSize = _draggedContainer.Parent!.TopControl.ClientSize;
			if (draggedControl.Bottom > clientSize.Height) draggedControl.Top = clientSize.Height - draggedControl.Height;
			if (draggedControl.Right > clientSize.Width) draggedControl.Left = clientSize.Width - draggedControl.Width;
		}
		private void BeginDrag(IContainer container)
		{
			_draggedContainer = container;
			_mouseMoveAction = DoDrag;
			_firstMove = true;
			
			Cursor = Cursors.SizeAll;
		}
		private void EndMosueMoveAction()
		{
			_draggedContainer = null;
			_mouseMoveAction = null;
			Cursor = Cursors.Default;
		}

		private void BeginResize(IContainer container)
		{
			Control control = container.TopControl;
			Cursor.Position = control.PointToScreen(new(control.Width, control.Height));
			_draggedContainer = container;
			_mouseMoveAction = DoResize;
			_firstMove = true;

			Cursor = Cursors.SizeAll;
		}
		private void DoResize(Point newPosition)
		{
			if (_draggedContainer == null) return;
			if (_firstMove)
			{
				_firstMove = false;
				return;
			}

			Control draggedControl = _draggedContainer.TopControl;
			if (draggedControl.Left < newPosition.X)
				draggedControl.Width = newPosition.X - draggedControl.Left;
			if (draggedControl.Top < newPosition.Y)
				draggedControl.Height = newPosition.Y - draggedControl.Top;
		}
	}
}
