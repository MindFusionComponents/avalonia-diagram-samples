//
// Copyright (c) 2026, MindFusion LLC - Bulgaria.
//

using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Platform;
using MindFusion.Diagramming.Avalonia;
using MindFusion.UI.Avalonia;
using RoutedEventArgs = global::Avalonia.Interactivity.RoutedEventArgs;

namespace MindFusion.Diagramming.Avalonia.Samples.CS.Demo
{
	public sealed class SampleEntry
	{
		public SampleEntry(string title, string file)
		{
			Title = title;
			File = file;
		}

		public string Title { get; }
		public string File { get; }
		public List<SampleEntry> Children { get; } = new List<SampleEntry>();
	}

	public partial class MainWindow : Window
	{
		private Diagram diagram;
		private Window overviewWindow;
		private readonly string filesPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Files");
		private readonly Dictionary<string, string> sourceCode = new Dictionary<string, string>();
		private string currentSampleTitle = "Flowchart";
		private readonly List<SampleEntry> navigableExamples = new List<SampleEntry>();
		public List<SampleEntry> ExampleCategories { get; } = new List<SampleEntry>();

		public MainWindow()
		{
			InitializeComponent();

			diagramView = this.FindControl<DiagramView>("diagramView");
			diagramRuler = this.FindControl<Ruler>("diagramRuler");
			examplesTree = this.FindControl<TreeView>("examplesTree");
			infoText = this.FindControl<TextBlock>("infoText");
			statusText = this.FindControl<TextBlock>("statusText");
			codeText = this.FindControl<TextBox>("codeText");
			languageBox = this.FindControl<ComboBox>("languageBox");
			diagramProperties = this.FindControl<PropertyGrid>("diagramProperties");
			selectedProperties = this.FindControl<PropertyGrid>("selectedProperties");
			overviewMenuItem = this.FindControl<MenuItem>("overviewMenuItem");
			rulerMenuItem = this.FindControl<MenuItem>("rulerMenuItem");

			DataContext = this;
			BuildExampleTree();
			BuildNavigableExamples();
			examplesTree.ItemsSource = ExampleCategories;
			LoadSourceCode();
			Opened += MainWindow_Opened;
			examplesTree.SelectionChanged += ExamplesTree_SelectionChanged;
			languageBox.SelectionChanged += LanguageBox_SelectionChanged;
			ShowSample("FlowChart", "Flowchart.xml");
		}

		private void InitializeComponent()
		{
			AvaloniaXamlLoader.Load(this);
		}

		private void BuildExampleTree()
		{
			AddCategory("FlowChart Diagrams",
				("FlowChart", "Flowchart.xml"),
				("LaneDiagram", "LaneDiagram.xml"),
				("DialogueChart", "Dialogue chart.xml"),
				("HierarchyChart", "Hierarchy chart.xml"),
				("ChemicalSynthesisTree", "Chemical synthesis tree.xml"),
				("ClassificationChart", "Classification chart.xml"),
				("GenealogyTree", "Genealogy tree.xml"));

			AddCategory("Special Nodes",
				("SvgNodes", "SvgNodes.xml"),
				("TreeViewNodes", "TreeViewNodes.xml"),
				("VisioNodes", null),
				("Containers", "Containers.xml"));

			AddCategory("Tables",
				("ErmDiagram", "ERM.xml"),
				("ClassHierarchyDiagram", "Class-hierarchy.xml"),
				("Database Relationship Diagram", "DatabaseRelationshipDiagram.xml"),
				("Spanning Cells", "SpanningCells.xml"));

			AddCategory("Links",
				("Arrowheads", "Heads.xml"),
				("Routing", "Routing.xml"),
				("Text Orientation", "TextOrientation.xml"),
				("Form Preservation", "FormPreservation.xml"),
				("Custom Draw Links", "CustomDrawLinks.xml"));

			var automaticLayouts = new SampleEntry("Automatic Layouts", null);
			var forceDirected = new SampleEntry("Force-directed", null);
			forceDirected.Children.Add(new SampleEntry("AnnealingLayoutPage", null));
			forceDirected.Children.Add(new SampleEntry("CircularLayoutPage", "CircularLayout.xml"));
			forceDirected.Children.Add(new SampleEntry("ClusteredLayoutPage", "ClusteredLayout.xml"));
			forceDirected.Children.Add(new SampleEntry("GridLayoutPage", "GridLayout.xml"));
			forceDirected.Children.Add(new SampleEntry("SpringLayoutPage", "SpringLayout.xml"));
			var treeLayouts = new SampleEntry("Tree", null);
			treeLayouts.Children.Add(new SampleEntry("TreeLayoutPage", "TreeLayout.xml"));
			treeLayouts.Children.Add(new SampleEntry("BigRadialLayoutPage", null));
			treeLayouts.Children.Add(new SampleEntry("LayeredLayoutPage", "LayeredLayout.xml"));
			var topologicalLayouts = new SampleEntry("Topological", null);
			topologicalLayouts.Children.Add(new SampleEntry("OrthogonalLayoutPage", "OrthogonalLayoutDiagram.xml"));
			topologicalLayouts.Children.Add(new SampleEntry("TopologicalLayoutPage", "TopologicalLayout.xml"));
			topologicalLayouts.Children.Add(new SampleEntry("OneWayLayoutPage", "OneWayLayout.xml"));
			automaticLayouts.Children.Add(forceDirected);
			automaticLayouts.Children.Add(treeLayouts);
			automaticLayouts.Children.Add(topologicalLayouts);
			ExampleCategories.Add(automaticLayouts);

			AddCategory("Graph Management",
				("BasicOperations", "BasicOperations.xml"),
				("PathfindingPage", "Pathfinding.xml"));

			AddCategory("Miscellaneous",
				("Themes", "Themes.xml"),
				("Rotation", "Rotation.xml"),
				("Rotation 2", "Rotation2.xml"),
				("Grouping", "Grouping.xml"),
				("DragAndDrop", "Drag and drop.xml"),
				("NodeShapes", null),
				("Owner-drawn Objects", "Owner-draw objects.xml"));

			AddCategory("Network Samples",
				("ReadyDiagram", "Ready diagram.xml"),
				("NetSample", "Overview.xml"));

			ExampleCategories.Add(new SampleEntry("VisualXMLSample", null));
			ExampleCategories.Add(new SampleEntry("OverviewPage", "Overview.xml"));
		}

		private void AddCategory(string title, params (string Title, string File)[] entries)
		{
			var category = new SampleEntry(title, null);
			foreach (var entry in entries)
			{
				category.Children.Add(new SampleEntry(entry.Title, entry.File));
			}

			ExampleCategories.Add(category);
		}

		private void BuildNavigableExamples()
		{
			navigableExamples.Clear();
			foreach (SampleEntry category in ExampleCategories)
				AddNavigableExamples(category);
			UpdateNavigationButtons();
		}

		private void AddNavigableExamples(SampleEntry entry)
		{
			if (entry.Children.Count == 0)
			{
				navigableExamples.Add(entry);
				return;
			}

			foreach (SampleEntry child in entry.Children)
				AddNavigableExamples(child);
		}

		private void UpdateNavigationButtons()
		{
			int index = GetCurrentExampleIndex();
			Button previous = this.FindControl<Button>("previousExampleButton");
			Button next = this.FindControl<Button>("nextExampleButton");
			if (previous != null)
				previous.IsEnabled = index > 0;
			if (next != null)
				next.IsEnabled = index >= 0 && index < navigableExamples.Count - 1;
		}

		private int GetCurrentExampleIndex()
		{
			for (int i = 0; i < navigableExamples.Count; i++)
			{
				if (navigableExamples[i].Title == currentSampleTitle)
					return i;
			}
			return -1;
		}

		private void NavigateToRelativeExample(int offset)
		{
			int index = GetCurrentExampleIndex();
			if (index < 0)
				index = 0;

			int target = index + offset;
			if (target < 0 || target >= navigableExamples.Count)
				return;

			SampleEntry sample = navigableExamples[target];
			ShowSample(sample.Title, sample.File);
		}

		private void PreviousExample_Click(object sender, RoutedEventArgs e)
		{
			NavigateToRelativeExample(-1);
		}

		private void NextExample_Click(object sender, RoutedEventArgs e)
		{
			NavigateToRelativeExample(1);
		}

		private void LoadSourceCode()
		{
			string sourcePath = System.IO.Path.Combine(filesPath, "Sources.xml");
			if (!File.Exists(sourcePath))
			{
				statusText.Text = "Source examples file is missing: " + sourcePath;
				return;
			}

			XDocument document = XDocument.Load(sourcePath);
			foreach (XElement element in document.Root.Elements("source"))
			{
				string id = (string)element.Attribute("id");
				if (!string.IsNullOrEmpty(id))
					sourceCode[id] = element.Value.Trim();
			}
		}

		private void ExamplesTree_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (examplesTree.SelectedItem is SampleEntry sample && sample.Children.Count == 0)
			{
				ShowSample(sample.Title, sample.File);
			}
		}

		private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (sourceCode != null)
				ShowSourceCode(currentSampleTitle);
		}

		private void ShowSample(string title, string fileName)
		{
			currentSampleTitle = title;
			infoText.Text = "This program demonstrates various MindFusion Diagramming features. Current example: " + title + ".";
			ShowSourceCode(title);
			CreateDiagram();
			UpdateNavigationButtons();

			if (string.IsNullOrEmpty(fileName))
			{
				if (title == "VisioNodes")
				{
					LoadVisioExamples();
					statusText.Text = "Visio nodes loaded from UAsymbols.vsx.";
					UpdatePropertyPanels();
					return;
				}
				if (title == "NodeShapes")
				{
					LoadNodeShapes();
					statusText.Text = "Node shape gallery loaded.";
					UpdatePropertyPanels();
					return;
				}

				statusText.Text = title + " is not yet ported to Avalonia.";
				UpdatePropertyPanels();
				return;
			}

			string path = System.IO.Path.Combine(filesPath, fileName);
			if (!File.Exists(path))
			{
				statusText.Text = "Diagram data for " + title + " is not available in the sample files.";
				UpdatePropertyPanels();
				return;
			}

			diagram.LoadFromXml(path);
			if (title == "Custom Draw Links")
			{
				diagramView.Behavior = Behavior.Modify;
				diagram.BackBrush = new SolidColorBrush(Color.Parse("#FFF2FAFF"));
			}
			if (title == "DragAndDrop")
			{
				LoadDragAndDropExample();
			}
			diagram.UndoManager.History.Clear();
			statusText.Text = title + " loaded.";
			UpdatePropertyPanels();
			UpdateNavigationButtons();
		}

		private void LoadVisioExamples()
		{
			string stencilPath = System.IO.Path.Combine(filesPath, "VisioStencils", "UAsymbols.vsx");
			if (!File.Exists(stencilPath))
			{
				statusText.Text = "The Visio stencil file is missing.";
				return;
			}

			XDocument stencil = XDocument.Load(stencilPath);
			XElement[] masters = stencil.Descendants()
				.Where(element => element.Name.LocalName == "Master")
				.ToArray();

			int x = 20;
			int y = 20;
			int column = 0;
			foreach (XElement master in masters)
			{
				string masterName = (string)master.Attribute("NameU");
				if (string.IsNullOrEmpty(masterName))
					continue;

				ShapeNode node = diagram.Factory.CreateShapeNode(x, y, 66, 66);
				node.Shape = Shapes.Rectangle;
				node.Brush = new SolidColorBrush(Color.Parse(column % 2 == 0 ? "#FFDDEEFF" : "#FFE8F3E8"));
				node.Stroke = new SolidColorBrush(Color.Parse("#FF6688AA"));
				node.StrokeThickness = 1;
				node.CustomDraw = CustomDraw.Full;

				XElement iconElement = master.Elements()
					.FirstOrDefault(element => element.Name.LocalName == "Icon");
				if (iconElement != null)
				{
					try
					{
						node.Tag = DecodeIcoIcon(System.Convert.FromBase64String(iconElement.Value.Trim()));
					}
					catch
					{
						node.Tag = null;
					}
				}

				ShapeNode label = diagram.Factory.CreateShapeNode(x - 5, y + 68, 76, 24);
				label.Shape = Shapes.Rectangle;
				label.Text = masterName;
				label.Transparent = true;
				label.FontSize = 8;
				label.Locked = true;
				label.AttachTo(node, AttachToNode.BottomLeft);

				column++;
				x += 92;
				if (column % 7 == 0)
				{
					column = 0;
					x = 20;
					y += 112;
				}
			}

			diagram.ResizeToFitItems(20);
		}

		private void LoadNodeShapes()
		{
			diagram.BackBrush = new SolidColorBrush(Colors.Azure);
			double horizontalSize = 72.96;
			double verticalSize = 72.96;
			const int shapesPerLine = 8;
			int index = 0;

			foreach (Shape shape in Shape.Shapes)
			{
				if (shape.Outline == null)
					continue;
				if (shape.Id == "RevWithCirc" || shape.Id == "DoubleArrow")
					continue;

				double x = (index % shapesPerLine) * (horizontalSize + 19.2) + 7.68;
				double y = (index / shapesPerLine) * (verticalSize + 57.6);

				ShapeNode shapeNode = diagram.Factory.CreateShapeNode(
					x, y, horizontalSize, verticalSize);
				shapeNode.Shape = shape;
				shapeNode.Stroke = new SolidColorBrush(Colors.Black);
				shapeNode.Brush = new LinearGradientBrush
				{
					StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
					EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
					GradientStops =
					{
						new GradientStop(Color.FromArgb(100, 255, 255, 255), 0),
						new GradientStop(Color.FromArgb(255, 0, 128, 192), 1)
					}
				};

				ShapeNode label = diagram.Factory.CreateShapeNode(
					x, y + verticalSize + 3.36, horizontalSize, 15.72);
				label.Text = shape.Id;
				label.FontSize = 10;
				label.Locked = true;
				label.Transparent = true;
				label.Shape = Shapes.Rectangle;
				label.TextAlignment = global::Avalonia.Media.TextAlignment.Center;

				index++;
			}

			diagram.NodeEffects.Add(new GlassEffect());
			diagram.ResizeToFitItems(4);
		}

		private void LoadDragAndDropExample()
		{
			diagram.ClearAll();
			diagram.BackBrush = new SolidColorBrush(Colors.White);

			ShapeNode instruction = diagram.Factory.CreateShapeNode(10, 10, 384, 76.8);
			instruction.Transparent = true;
			instruction.Text = "Drag a sample item over the document area";
			instruction.TextBrush = new SolidColorBrush(Colors.Black);
			instruction.FontSize = 16;
			instruction.Locked = true;

			string[] sourceItems = { "Diagram item", "Listbox item", "Image item" };
			for (int i = 0; i < sourceItems.Length; i++)
			{
				ShapeNode source = diagram.Factory.CreateShapeNode(30 + i * 120, 100, 96, 56);
				source.Text = sourceItems[i];
				source.TextAlignment = global::Avalonia.Media.TextAlignment.Center;
				source.Brush = new SolidColorBrush(i == 2 ? Color.Parse("#FFD6EFF8") : Color.Parse("#FFE6F0FF"));
				source.Stroke = new SolidColorBrush(Colors.SteelBlue);
				source.Tag = "DragSource|" + sourceItems[i];
			}

			DragDrop.SetAllowDrop(diagramView, true);
			DragDrop.RemoveDropHandler(diagramView, DiagramView_Drop);
			DragDrop.AddDropHandler(diagramView, DiagramView_Drop);
			diagramView.PointerPressed -= DiagramView_DragSourcePressed;
			diagramView.PointerPressed += DiagramView_DragSourcePressed;
		}

		private async void DiagramView_DragSourcePressed(object sender, PointerPressedEventArgs e)
		{
			if (currentSampleTitle != "DragAndDrop" || diagram.ActiveItem is not ShapeNode source)
				return;
			if (source.Tag is not string tag || !tag.StartsWith("DragSource|", StringComparison.Ordinal))
				return;
			if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
				return;

			var transfer = new DataTransfer();
			transfer.Add(DataTransferItem.CreateText(tag.Substring("DragSource|".Length)));
			await DragDrop.DoDragDropAsync(e, transfer, DragDropEffects.Copy);
		}

		private void DiagramView_Drop(object sender, DragEventArgs e)
		{
			if (currentSampleTitle != "DragAndDrop")
				return;

			string text = null;
			foreach (DataTransferItem item in e.DataTransfer.Items)
			{
				text = item.TryGetRaw(DataFormat.Text) as string;
				if (!string.IsNullOrEmpty(text))
					break;
			}
			if (string.IsNullOrEmpty(text))
				return;

			global::Avalonia.Point position = e.GetPosition(diagramView);
			ShapeNode dropped = diagram.Factory.CreateShapeNode(
				position.X - 48, position.Y - 28, 96, 56);
			dropped.Text = text;
			dropped.TextAlignment = global::Avalonia.Media.TextAlignment.Center;
			dropped.Brush = new SolidColorBrush(Color.Parse("#FFDDEEFF"));
			dropped.Stroke = new SolidColorBrush(Colors.SteelBlue);
			e.DragEffects = DragDropEffects.Copy;
			e.Handled = true;
			statusText.Text = "Dropped " + text + ".";
			UpdatePropertyPanels();
		}

		private void ShowSourceCode(string title)
		{
			string languageSuffix = languageBox.SelectedIndex == 1 ? ".vb" : ".cs";
			string normalizedTitle = NormalizeIdentifier(title);
			KeyValuePair<string, string> match = sourceCode.FirstOrDefault(entry =>
			{
				string id = entry.Key;
				return id.EndsWith("." + normalizedTitle + languageSuffix, StringComparison.OrdinalIgnoreCase) ||
					id.EndsWith("." + normalizedTitle + "Page" + languageSuffix, StringComparison.OrdinalIgnoreCase);
			});

			codeText.Text = match.Key != null
				? match.Value
				: "Source listing for this example is not available.";
		}

		private static string NormalizeIdentifier(string value)
		{
			return new string(value.Where(char.IsLetterOrDigit).ToArray());
		}

		private void CreateDiagram()
		{
			diagram = new Diagram
			{
				Bounds = new global::Avalonia.Rect(0, 0, 800, 900),
				BackBrush = new SolidColorBrush(Color.Parse("#FFDCDCFF"))
			};
			diagram.UndoManager.UndoEnabled = true;
			diagram.UndoManager.History.Capacity = 200;
			diagram.SelectionChanged += Diagram_SelectionChanged;
			diagram.DrawNode += Diagram_DrawNode;
			diagram.DrawLink += Diagram_DrawLink;
			diagramView.Diagram = diagram;
		}

		private void Diagram_DrawNode(object sender, DrawNodeEventArgs e)
		{
			if (currentSampleTitle == "VisioNodes" && e.Node is ShapeNode visioNode)
			{
				Rect rect = new Rect(0, 0, visioNode.Bounds.Width, visioNode.Bounds.Height);
				e.Graphics.DrawRectangle(visioNode.Brush, null, rect);
				e.Graphics.DrawRectangle(null,
					new Pen(visioNode.Stroke ?? new SolidColorBrush(Colors.SteelBlue),
						visioNode.StrokeThickness),
					rect);
				if (visioNode.Tag is WriteableBitmap icon)
				{
					Rect imageRect = new Rect(
						rect.X + 6,
						rect.Y + 6,
						Math.Max(1, rect.Width - 12),
						Math.Max(1, rect.Height - 12));
					e.Graphics.DrawImage(icon, imageRect);
				}
				return;
			}

			if (currentSampleTitle != "Custom Draw Links" || !(e.Node is ShapeNode node))
				return;

			double fillLevel = node.Tag is double tag
				? tag
				: node.Tag != null && double.TryParse(node.Tag.ToString(), NumberStyles.Float,
					CultureInfo.CurrentCulture, out double parsed) ? parsed : 0;
			fillLevel = Math.Clamp(fillLevel, 0, 100);

			Rect customRect = new Rect(0, 0, node.Bounds.Width, node.Bounds.Height);
			double fillHeight = customRect.Height * fillLevel / 100.0;
			Rect fillRect = new Rect(customRect.X, customRect.Bottom - fillHeight, customRect.Width, fillHeight);
			IBrush background = new SolidColorBrush(Color.FromArgb(125, 128, 128, 128));
			IBrush fill = node.Brush ?? new SolidColorBrush(Colors.LightBlue);

			e.Graphics.DrawEllipse(background, null, customRect);
			if (fillHeight > 0)
			{
				using (e.Graphics.PushClip(customRect))
					e.Graphics.DrawRectangle(fill, null, fillRect);
			}
			e.Graphics.DrawEllipse(null,
				new Pen(new SolidColorBrush(Colors.Black), node.StrokeThickness),
				customRect);
		}

		private void Diagram_DrawLink(object sender, DrawLinkEventArgs e)
		{
			if (currentSampleTitle != "Custom Draw Links" || e.Points.Count < 2)
				return;

			IBrush brush = e.Link.Origin is ShapeNode origin && origin.Brush != null
				? origin.Brush
				: new SolidColorBrush(Colors.Gray);
			Pen pen = new Pen(brush, Math.Max(2, e.Link.StrokeThickness));

			for (int i = 1; i < e.Points.Count; i++)
				e.Graphics.DrawLine(pen, e.Points[i - 1], e.Points[i]);
		}

		private static WriteableBitmap DecodeIcoIcon(byte[] ico)
		{
			if (ico.Length < 22)
				return null;

			using var stream = new MemoryStream(ico, false);
			using var reader = new BinaryReader(stream);
			reader.ReadUInt16();
			ushort imageType = reader.ReadUInt16();
			ushort imageCount = reader.ReadUInt16();
			if (imageType != 1 || imageCount == 0)
				return null;

			byte width = reader.ReadByte();
			byte height = reader.ReadByte();
			reader.ReadByte();
			reader.ReadByte();
			reader.ReadUInt16();
			reader.ReadUInt16();
			uint imageSize = reader.ReadUInt32();
			uint imageOffset = reader.ReadUInt32();

			stream.Position = imageOffset;
			uint headerSize = reader.ReadUInt32();
			if (headerSize < 40)
				return null;

			int dibWidth = reader.ReadInt32();
			int dibHeight = reader.ReadInt32();
			reader.ReadUInt16();
			ushort bitsPerPixel = reader.ReadUInt16();
			uint compression = reader.ReadUInt32();
			reader.ReadUInt32();
			reader.ReadInt32();
			reader.ReadInt32();
			uint colorsUsed = reader.ReadUInt32();
			reader.ReadUInt32();

			if (dibWidth <= 0 || dibHeight <= 0 || compression != 0)
				return null;

			int iconWidth = width == 0 ? dibWidth : width;
			int iconHeight = height == 0 ? dibHeight / 2 : height;
			int xorHeight = Math.Min(iconHeight, dibHeight / 2);

			uint[] palette = null;
			if (bitsPerPixel <= 8)
			{
				int paletteCount = colorsUsed != 0
					? (int)colorsUsed
					: 1 << bitsPerPixel;
				palette = new uint[paletteCount];
				for (int i = 0; i < paletteCount; i++)
				{
					byte blue = reader.ReadByte();
					byte green = reader.ReadByte();
					byte red = reader.ReadByte();
					reader.ReadByte();
					palette[i] = (0xFFu << 24) | (uint)(red << 16) | (uint)(green << 8) | blue;
				}
			}

			int xorStride = (iconWidth * bitsPerPixel + 31) / 32 * 4;
			int xorOffset = (int)(imageOffset + headerSize +
				(bitsPerPixel <= 8 ? (colorsUsed != 0 ? colorsUsed : (uint)(1 << bitsPerPixel)) * 4 : 0));
			if (xorOffset + xorStride * xorHeight > ico.Length)
				return null;

			int maskStride = (iconWidth + 31) / 32 * 4;
			int maskOffset = xorOffset + xorStride * xorHeight;
			byte[] pixels = new byte[iconWidth * iconHeight * 4];

			for (int sourceRow = 0; sourceRow < xorHeight; sourceRow++)
			{
				int targetRow = xorHeight - 1 - sourceRow;
				for (int x = 0; x < iconWidth; x++)
				{
					uint red, green, blue, alpha;
					int byteIndex = xorOffset + sourceRow * xorStride;

					if (bitsPerPixel == 4)
					{
						byte packed = ico[byteIndex + x / 2];
						uint colorIndex = (x % 2 == 0)
							? (uint)((packed >> 4) & 0x0F)
							: (uint)(packed & 0x0F);
						uint argb = palette[colorIndex];
						blue = argb & 0xFF;
						green = (argb >> 8) & 0xFF;
						red = (argb >> 16) & 0xFF;
						alpha = 0xFF;
					}
					else if (bitsPerPixel == 8)
					{
						uint argb = palette[ico[byteIndex + x]];
						blue = argb & 0xFF;
						green = (argb >> 8) & 0xFF;
						red = (argb >> 16) & 0xFF;
						alpha = 0xFF;
					}
					else if (bitsPerPixel == 24)
					{
						int index = byteIndex + x * 3;
						blue = ico[index];
						green = ico[index + 1];
						red = ico[index + 2];
						alpha = 0xFF;
					}
					else if (bitsPerPixel == 32)
					{
						int index = byteIndex + x * 4;
						blue = ico[index];
						green = ico[index + 1];
						red = ico[index + 2];
						alpha = ico[index + 3];
					}
					else
					{
						red = green = blue = alpha = 0;
					}

					if (maskOffset + sourceRow * maskStride < ico.Length)
					{
						byte mask = ico[maskOffset + sourceRow * maskStride + x / 8];
						if ((mask & (0x80 >> (x % 8))) != 0)
							alpha = 0;
					}

					int pixelOffset = (targetRow * iconWidth + x) * 4;
					pixels[pixelOffset] = (byte)blue;
					pixels[pixelOffset + 1] = (byte)green;
					pixels[pixelOffset + 2] = (byte)red;
					pixels[pixelOffset + 3] = (byte)alpha;
				}
			}

			var bitmap = new WriteableBitmap(
				new PixelSize(iconWidth, iconHeight),
				new global::Avalonia.Vector(96, 96),
				PixelFormat.Bgra8888,
				AlphaFormat.Premul);
			using (ILockedFramebuffer framebuffer = bitmap.Lock())
			{
				for (int y = 0; y < iconHeight; y++)
				{
					int sourceOffset = y * iconWidth * 4;
					IntPtr row = framebuffer.Address + y * framebuffer.RowBytes;
					Marshal.Copy(pixels, sourceOffset, row, iconWidth * 4);
				}
			}
			return bitmap;
		}

		private void Diagram_SelectionChanged(object sender, EventArgs e)
		{
			UpdatePropertyPanels();
		}

		private void UpdatePropertyPanels()
		{
			diagramProperties.SelectedObject = diagram;
			diagramProperties.Update();

			DiagramItem selectedItem = diagram.ActiveItem;
			if (selectedItem == null && diagram.Selection.Items.Count > 0)
				selectedItem = diagram.Selection.Items[0];

			selectedProperties.SelectedObject = selectedItem;
			selectedProperties.Update();
		}

		private void NewDiagram_Click(object sender, RoutedEventArgs e)
		{
			currentSampleTitle = string.Empty;
			CreateDiagram();
			infoText.Text = "Create a new diagram using the Diagramming controls.";
			codeText.Text = "Source listing for this example is not available.";
			statusText.Text = "New diagram.";
			UpdatePropertyPanels();
		}

		private async void OpenDiagram_Click(object sender, RoutedEventArgs e)
		{
			IStorageFile file = (await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
			{
				Title = "Open diagram",
				AllowMultiple = false,
				FileTypeFilter = new[]
				{
					new FilePickerFileType("MindFusion diagram") { Patterns = new[] { "*.xml" } }
				}
			})).FirstOrDefault();

			if (file == null)
				return;

			CreateDiagram();
			diagram.LoadFromXml(file.Path.LocalPath);
			diagram.UndoManager.History.Clear();
			currentSampleTitle = System.IO.Path.GetFileNameWithoutExtension(file.Path.LocalPath);
			infoText.Text = "Loaded diagram: " + currentSampleTitle;
			ShowSourceCode(currentSampleTitle);
			statusText.Text = "Diagram loaded.";
			UpdatePropertyPanels();
		}

		private async void SaveDiagram_Click(object sender, RoutedEventArgs e)
		{
			IStorageFile file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
			{
				Title = "Save diagram",
				SuggestedFileName = "Diagram.xml",
				DefaultExtension = "xml",
				FileTypeChoices = new[]
				{
					new FilePickerFileType("MindFusion diagram") { Patterns = new[] { "*.xml" } }
				}
			});

			if (file == null)
				return;

			diagram.SaveToXml(file.Path.LocalPath);
			statusText.Text = "Diagram saved.";
		}

		private async void Print_Click(object sender, RoutedEventArgs e)
		{
			await ExportDiagramImageAsync();
		}

		private void PrintPreview_Click(object sender, RoutedEventArgs e)
		{
			var bitmap = diagram.CreateImage();
			var previewImage = new Image
			{
				Source = bitmap,
				Stretch = Stretch.Uniform
			};
			var exportButton = new Button { Content = "Export PNG..." };
			exportButton.Click += async (_, _) => await ExportDiagramImageAsync();
			var closeButton = new Button { Content = "Close" };
			var buttons = new StackPanel
			{
				Orientation = global::Avalonia.Layout.Orientation.Horizontal,
				HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right,
				Spacing = 8,
				Margin = new Thickness(8),
				Children = { exportButton, closeButton }
			};
			var previewWindow = new Window
			{
				Title = "Print Preview",
				Width = 900,
				Height = 700,
				Content = new Grid
				{
					RowDefinitions = RowDefinitions.Parse("*,Auto"),
					Children =
					{
						new ScrollViewer { Content = previewImage },
						buttons
					}
				}
			};
			Grid.SetRow(buttons, 1);
			closeButton.Click += (_, _) => previewWindow.Close();
			previewWindow.Closed += (_, _) => bitmap.Dispose();
			previewWindow.Show(this);
			statusText.Text = "Print preview opened. Export the diagram image to print it with your system's image viewer.";
		}

		private async System.Threading.Tasks.Task ExportDiagramImageAsync()
		{
			IStorageFile file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
			{
				Title = "Export PNG for printing",
				SuggestedFileName = "Diagram.png",
				DefaultExtension = "png",
				FileTypeChoices = new[]
				{
					new FilePickerFileType("PNG image") { Patterns = new[] { "*.png" } }
				}
			});

			if (file == null)
				return;

			using (var bitmap = diagram.CreateImage())
				bitmap.Save(file.Path.LocalPath, PngBitmapEncoderOptions.Default);

			statusText.Text = "Diagram image exported. Open it in your system image viewer to print.";
		}

		private async void CopySource_Click(object sender, RoutedEventArgs e)
		{
			var data = new DataTransfer();
			data.Add(DataTransferItem.CreateText(codeText.Text ?? string.Empty));
			await Clipboard.SetDataAsync(data);
			statusText.Text = "Source code copied to clipboard.";
		}

		private void Exit_Click(object sender, RoutedEventArgs e)
		{
			Close();
		}

		private void Undo_Click(object sender, RoutedEventArgs e)
		{
			if (diagram.UndoManager.History.NextUndo == null)
			{
				statusText.Text = "Nothing to undo.";
				return;
			}

			diagram.UndoManager.Undo();
			statusText.Text = "Undo completed.";
			UpdatePropertyPanels();
		}

		private void Redo_Click(object sender, RoutedEventArgs e)
		{
			if (diagram.UndoManager.History.NextRedo == null)
			{
				statusText.Text = "Nothing to redo.";
				return;
			}

			diagram.UndoManager.Redo();
			statusText.Text = "Redo completed.";
			UpdatePropertyPanels();
		}

		private void Delete_Click(object sender, RoutedEventArgs e)
		{
			foreach (DiagramItem item in diagram.Selection.Items.ToArray())
				diagram.Items.Remove(item);
			UpdatePropertyPanels();
		}

		private async void Cut_Click(object sender, RoutedEventArgs e)
		{
			await diagram.CutToClipboardAsync(false);
			UpdatePropertyPanels();
		}

		private async void Copy_Click(object sender, RoutedEventArgs e)
		{
			await diagram.CopyToClipboardAsync(false);
		}

		private async void Paste_Click(object sender, RoutedEventArgs e)
		{
			await diagram.PasteFromClipboardAsync(new global::Avalonia.Vector(10, 10));
			UpdatePropertyPanels();
		}

		private void Group_Click(object sender, RoutedEventArgs e)
		{
			DiagramItem activeItem = diagram.ActiveItem;
			if (activeItem == null && diagram.Selection.Items.Count > 0)
				activeItem = diagram.Selection.Items[0];

			if (activeItem == null)
			{
				statusText.Text = "Select multiple diagram items before grouping.";
				return;
			}

			DiagramNode[] nodesToAttach = diagram.Selection.Nodes
				.Where(node => node != activeItem)
				.ToArray();
			if ((activeItem is DiagramNode && nodesToAttach.Length == 0) ||
				(activeItem is DiagramLink && nodesToAttach.Length == 0))
			{
				statusText.Text = "Select at least two nodes, or a link and one or more nodes, before grouping.";
				return;
			}

			if (!(activeItem is DiagramNode) && !(activeItem is DiagramLink))
			{
				statusText.Text = "The selected diagram item cannot be grouped.";
				return;
			}

			Group group = diagram.Factory.CreateGroup(activeItem);
			if (group == null)
			{
				statusText.Text = "The selected item could not be grouped.";
				return;
			}

			if (activeItem is DiagramLink activeLink)
			{
				int segmentCount = activeLink.SegmentCount + 1;
				int index = 0;
				foreach (DiagramNode node in nodesToAttach)
					group.AttachToLinkPoint(node, index++ % segmentCount);
			}
			else
			{
				foreach (DiagramNode node in nodesToAttach)
					group.AttachToCorner(node, 0);
			}

			statusText.Text = "Grouped " + (nodesToAttach.Length + 1) +
				" items. Move the main item to move the group.";
			UpdatePropertyPanels();
		}

		private void Ungroup_Click(object sender, RoutedEventArgs e)
		{
			DiagramItem activeItem = diagram.ActiveItem;
			if (activeItem == null && diagram.Selection.Items.Count > 0)
				activeItem = diagram.Selection.Items[0];

			Group group = activeItem == null
				? null
				: diagram.Groups.FirstOrDefault(candidate =>
					candidate.MainItem == activeItem ||
					(activeItem is DiagramNode node && candidate.AttachedNodes.Contains(node)));
			if (group == null)
			{
				statusText.Text = "The selected item is not part of a group.";
				return;
			}

			diagram.Groups.Remove(group);
			statusText.Text = "Group removed.";
			UpdatePropertyPanels();
		}

		private void UnlockAll_Click(object sender, RoutedEventArgs e)
		{
			DiagramItem[] lockedItems = diagram.Items.Where(item => item.Locked).ToArray();
			foreach (DiagramItem item in lockedItems)
				item.Locked = false;

			statusText.Text = lockedItems.Length == 0
				? "There are no locked items to unlock."
				: "Unlocked " + lockedItems.Length + " item(s).";
			UpdatePropertyPanels();
		}

		private void RouteAll_Click(object sender, RoutedEventArgs e)
		{
			diagram.RouteAllLinks();
			UpdatePropertyPanels();
		}

		private void MainWindow_Opened(object sender, EventArgs e)
		{
			SetOverviewVisible(true);
		}

		private void Overview_Click(object sender, RoutedEventArgs e)
		{
			SetOverviewVisible(overviewMenuItem.IsChecked);
		}

		private void SetOverviewVisible(bool isVisible)
		{
			if (isVisible)
			{
				if (overviewWindow == null)
				{
					var overview = new MindFusion.Diagramming.Avalonia.Overview
					{
						DiagramView = diagramView,
						AllowZoom = true,
						ShowScrollbars = true
					};
					overviewWindow = new Window
					{
						Title = "Diagram Overview",
						Width = 340,
						Height = 260,
						MinWidth = 240,
						MinHeight = 180,
						Content = overview
					};
					overviewWindow.Closed += (_, _) =>
					{
						overviewWindow = null;
						overviewMenuItem.IsChecked = false;
					};
				}

				if (!overviewWindow.IsVisible)
					overviewWindow.Show(this);
			}
			else if (overviewWindow != null && overviewWindow.IsVisible)
			{
				overviewWindow.Hide();
			}

			overviewMenuItem.IsChecked = isVisible;
		}

		private void Ruler_Click(object sender, RoutedEventArgs e)
		{
			diagramRuler.HorizontalScaleVisible = rulerMenuItem.IsChecked;
			diagramRuler.VerticalScaleVisible = rulerMenuItem.IsChecked;
		}

		private void About_Click(object sender, RoutedEventArgs e)
		{
			infoText.Text = "MindFusion.Diagramming for Avalonia UI demo.";
		}

	}
}
