using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using MindFusion.Diagramming.Avalonia;
using MindFusion.Diagramming.Avalonia.Behaviors;

namespace Tutorial4
{
	public partial class MainWindow : Window
	{
		public MainWindow()
		{
			InitializeComponent();

			// enable serialization of the custom class
			Diagram.RegisterItemClass(typeof(OrgChartNode), "my:OrgChartNode", 1);

			// Setup Diagram Defaults
			var diagram = diagramView.Diagram;
			diagram.Bounds = new Rect(0, 0, 1000, 1000);
			diagram.AlignToGrid = false;
			diagram.BackBrush = new SolidColorBrush(Colors.White);
			diagram.DefaultShape = Shapes.Rectangle;
			diagram.NodeCreated += OnNodeCreated;

			// enable drawing OrgChartNodes with the mouse
			diagramView.CustomBehavior = new LinkNodesBehavior<OrgChartNode>(
				diagramView, d => new OrgChartNode());

			diagram.UndoManager.UndoEnabled = true;

			// Setup ItemListView prototype items
			var nodePrototype1 = new OrgChartNode
			{
				Bounds = new Rect(0, 0, 140, 70),
				Title = "CEO",
				FullName = "Type here",
				Text = "Chief executive officer",
				Image = LoadImage("016.png")
			};
			itemListView.Items.Add(nodePrototype1);

			var nodePrototype2 = new OrgChartNode
			{
				Bounds = new Rect(0, 0, 140, 70),
				Title = "CIO",
				FullName = "Type here",
				Text = "Chief information officer",
				Image = LoadImage("ac0026-64.png")
			};
			itemListView.Items.Add(nodePrototype2);

			itemListView.NewInstanceSize = new Size(240, 100);

			// Force wrapping correction initially
			CorrectNodeWrapping();
		}

		private void OnNodeCreated(object? sender, NodeEventArgs e)
		{
			var node = e.Node as OrgChartNode;
			if (node != null && node.Image == null)
			{
				node.Image = LoadImage("016.png");
				node.Title = "new node";
				node.FullName = "new node";
				node.Text = "new node";
			}
		}

		private async void btnSaveClick(object? sender, RoutedEventArgs e)
		{
			var topLevel = TopLevel.GetTopLevel(this);
			if (topLevel == null) return;

			var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
			{
				Title = "Save Diagram",
				DefaultExtension = "xml",
				FileTypeChoices = new[]
				{
					new FilePickerFileType("XML Files") { Patterns = new[] { "*.xml" } }
				}
			});

			if (file != null)
			{
				diagramView.Diagram.SaveToXml(file.Path.LocalPath);
			}
		}

		private async void btnLoadClick(object? sender, RoutedEventArgs e)
		{
			var topLevel = TopLevel.GetTopLevel(this);
			if (topLevel == null) return;

			var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
			{
				Title = "Open Diagram",
				AllowMultiple = false,
				FileTypeFilter = new[]
				{
					new FilePickerFileType("XML Files") { Patterns = new[] { "*.xml" } }
				}
			});

			if (files != null && files.Count > 0)
			{
				diagramView.Diagram.LoadFromXml(files[0].Path.LocalPath);

				// Force wrapping correction after load
				CorrectNodeWrapping();
			}
		}

		private void btnUndoClick(object? sender, RoutedEventArgs e)
		{
			diagramView.Diagram.UndoManager.Undo();
		}

		private void btnRedoClick(object? sender, RoutedEventArgs e)
		{
			diagramView.Diagram.UndoManager.Redo();
		}

		private void CorrectNodeWrapping()
		{
			Avalonia.Threading.Dispatcher.UIThread.Post(() =>
			{
				diagramView.InvalidateMeasure();
				diagramView.InvalidateArrange();
			}, Avalonia.Threading.DispatcherPriority.Loaded);
		}

		private IImage? LoadImage(string imageName)
		{
			try
			{
				var path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, imageName);
				if (File.Exists(path))
				{
					return new Avalonia.Media.Imaging.Bitmap(path);
				}
			}
			catch (Exception)
			{
			}
			return null;
		}
	}
}