using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using MindFusion.Diagramming.Avalonia;

namespace Magnifier
{
	public partial class MainWindow : Window
	{
		public MainWindow()
		{
			InitializeComponent();

			var diagram = diagramView.Diagram;
			diagram.BackBrush = new SolidColorBrush(Colors.White);

			// Add some sample nodes to demonstrate the magnifier
			var node1 = diagram.Factory.CreateShapeNode(50, 50, 120, 80);
			node1.Text = "CEO\nJohn Smith";
			node1.Brush = new SolidColorBrush(Color.Parse("#CEE3F6"));

			var node2 = diagram.Factory.CreateShapeNode(250, 50, 120, 80);
			node2.Text = "CTO\nJane Doe";
			node2.Brush = new SolidColorBrush(Color.Parse("#D8F6CE"));

			var node3 = diagram.Factory.CreateShapeNode(150, 200, 120, 80);
			node3.Text = "Lead Dev\nAlex Ray";
			node3.Brush = new SolidColorBrush(Color.Parse("#F6CECE"));

			diagram.Factory.CreateDiagramLink(node1, node3);
			diagram.Factory.CreateDiagramLink(node2, node3);

			diagram.MagnifierWidth = 150;
			diagram.MagnifierHeight = 150;
			diagram.MagnifierFactor = 150;
		}

		private void OnEnableChanged(object? sender, RoutedEventArgs e)
		{
			if (diagramView == null) return;

			if (radioNever.IsChecked == true)
			{
				diagramView.MagnifierEnabled = false;
				diagramView.ModifierKeyActions.Alt = ModifierKeyAction.None;
				diagramView.RightButtonActions = MouseButtonActions.Cancel;
			}
			else if (radioOnRightClick.IsChecked == true)
			{
				diagramView.MagnifierEnabled = false;
				diagramView.ModifierKeyActions.Alt = ModifierKeyAction.None;
				diagramView.RightButtonActions = MouseButtonActions.Magnify;
			}
			else if (radioOnAlt.IsChecked == true)
			{
				diagramView.MagnifierEnabled = false;
				diagramView.ModifierKeyActions.Alt = ModifierKeyAction.Magnify;
				diagramView.RightButtonActions = MouseButtonActions.Cancel;
			}
			else if (radioAlways.IsChecked == true)
			{
				diagramView.MagnifierEnabled = true;
				diagramView.ModifierKeyActions.Alt = ModifierKeyAction.None;
				diagramView.RightButtonActions = MouseButtonActions.Cancel;
			}
		}

		private void OnAppearanceChanged(object? sender, RoutedEventArgs e)
		{
			if (diagramView?.Diagram == null) return;

			if (radioDefault.IsChecked == true)
			{
				diagramView.Diagram.MagnifierStyle = null!;
			}
			else if (radioCustom.IsChecked == true)
			{
				if (Resources.TryGetResource("CustomMagnifier", null, out var resource) && resource is Avalonia.Styling.Style customStyle)
				{
					diagramView.Diagram.MagnifierStyle = customStyle;
				}
			}
		}

		private void OnSizeValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
		{
			if (diagramView?.Diagram != null && sliderSize != null)
			{
				diagramView.Diagram.MagnifierWidth = sliderSize.Value;
				diagramView.Diagram.MagnifierHeight = sliderSize.Value;
			}
		}

		private void OnZoomValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
		{
			if (diagramView?.Diagram != null && sliderZoom != null)
			{
				diagramView.Diagram.MagnifierFactor = sliderZoom.Value;
			}
		}
	}
}