using Avalonia.Controls;
using Avalonia.Input;
using System;
using System.Threading.Tasks;
using MindFusion.Diagramming.Avalonia;
using System.Reflection;
using Avalonia.Media;

namespace CircuitDesigner
{
	public partial class MainWindow : Window
	{
		private int idCounter = 1;
		private float originalWidth;
		private float originalHeight;

		public MainWindow()
		{
			InitializeComponent();

			//Find the DiagramView control
			diagramView = this.FindControl<DiagramView>("diagramView");

			if (diagramView != null)
			{
				if (diagramView.Diagram == null)
				{
					diagramView.Diagram = new Diagram();
				}
			}

			//Setup the toolbox and events
			SetupToolboxComponents();

			var saveButton = this.FindControl<Button>("SaveButton");
			var loadButton = this.FindControl<Button>("LoadButton");
			var clearButton = this.FindControl<Button>("ClearButton");
			var simulateButton = this.FindControl<Button>("SimulateButton");

			if (saveButton != null) saveButton.Click += SaveButton_Click;
			if (loadButton != null) loadButton.Click += LoadButton_Click;
			if (clearButton != null) clearButton.Click += ClearButton_Click;
			if (simulateButton != null) simulateButton.Click += SimulateButton_Click;
			if (diagramView != null) diagramView.Diagram.NodeCreated += Diagram_NodeCreated;
			if (diagramView != null) diagramView.Diagram.SelectionChanged += Diagram_SelectionChanged;

			LoadInitialExampleCircuit();
		}

		private void LoadInitialExampleCircuit()
		{
			try
			{
				string examplePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "examples", "example.json");
				System.Diagnostics.Debug.WriteLine($"Attempting to load startup example circuit from: {examplePath}");

				if (System.IO.File.Exists(examplePath) && diagramView?.Diagram != null)
				{
					idCounter = DataManager.LoadCircuit(diagramView.Diagram, examplePath);
					PostLoadAnchorFix();
					System.Diagnostics.Debug.WriteLine($"[PASS] Loaded startup example circuit from: {examplePath}");
				}
				else
				{
					System.Diagnostics.Debug.WriteLine($"[INFO] No startup example found at: {examplePath}. Starting with blank canvas.");
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[ERROR] Failed to load startup example circuit: {ex.Message}");
			}
		}

		private void RunDiagnostics()
		{
			System.Diagnostics.Debug.WriteLine("===== DIAGNOSTIC REPORT =====");

			//Check DiagramView instance
			if (diagramView == null)
			{
				System.Diagnostics.Debug.WriteLine("[FAIL] diagramView control is NULL (not found in AXAML).");
			}
			else
			{
				System.Diagnostics.Debug.WriteLine("[PASS] diagramView control found.");
			}

			//Check Diagram model instance
			if (diagramView?.Diagram == null)
			{
				System.Diagnostics.Debug.WriteLine("[FAIL] diagramView.Diagram model is NULL.");
			}
			else
			{
				System.Diagnostics.Debug.WriteLine($"[PASS] diagramView.Diagram model is active. Nodes count: {diagramView.Diagram.Nodes.Count}, Links count: {diagramView.Diagram.Links.Count}");

				//Print details of each node currently in the model
				int index = 0;
				foreach (var node in diagramView.Diagram.Nodes)
				{
					System.Diagnostics.Debug.WriteLine($"   -> Node {index++}: Type={node.GetType().Name}, Bounds={node.Bounds}, Tag={node.Tag}");
				}
			}

			//Check ItemListView toolbox items
			var itemList = this.FindControl<MindFusion.Diagramming.Avalonia.ItemListView>("itemListComponents");
			if (itemList == null)
			{
				System.Diagnostics.Debug.WriteLine("[FAIL] itemListComponents control is NULL.");
			}
			else
			{
				System.Diagnostics.Debug.WriteLine($"[PASS] itemListComponents found. Palette items count: {itemList.Items.Count}");
			}

			System.Diagnostics.Debug.WriteLine("=============================");
		}

		private async void SaveButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
		{
			if (diagramView?.Diagram == null) return;

			var file = await StorageProvider.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
			{
				Title = "Save Circuit Diagram",
				DefaultExtension = "json",
				FileTypeChoices = new[]
				{
					new Avalonia.Platform.Storage.FilePickerFileType("Circuit Files") { Patterns = new[] { "*.json" } }
				}
			});

			if (file != null)
			{
				try
				{
					DataManager.SaveCircuit(diagramView.Diagram, file.Path.LocalPath);
				}
				catch (Exception ex)
				{
					System.Diagnostics.Debug.WriteLine($"Error saving: {ex.Message}");
				}
			}
		}

		private async void LoadButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
		{
			if (diagramView?.Diagram == null) return;

			if (CircuitSimulator.getSimulationRunning())
			{
				CircuitSimulator.StopSimulation(diagramView.Diagram);
			}

			var files = await StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
			{
				Title = "Open Circuit Diagram",
				AllowMultiple = false,
				FileTypeFilter = new[]
				{
					new Avalonia.Platform.Storage.FilePickerFileType("Circuit Files") { Patterns = new[] { "*.json" } }
				}
			});

			if (files.Count > 0)
			{
				try
				{
					idCounter = DataManager.LoadCircuit(diagramView.Diagram, files[0].Path.LocalPath);
				}
				catch (Exception ex)
				{
					System.Diagnostics.Debug.WriteLine($"Error loading: {ex.Message}");
					await ShowErrorDialog("Unable to load circuit", ex.Message);
				}
			}
		}

		private async Task ShowErrorDialog(string title, string message)
		{
			var dialog = new Window
			{
				Title = title,
				Width = 420,
				Height = 180,
				CanResize = false,
				WindowStartupLocation = WindowStartupLocation.CenterOwner
			};

			var closeButton = new Button
			{
				Content = "OK",
				HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
				MinWidth = 80
			};
			closeButton.Click += (_, _) => dialog.Close();

			dialog.Content = new StackPanel
			{
				Margin = new Avalonia.Thickness(16),
				Spacing = 12,
				Children =
				{
					new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
					closeButton
				}
			};

			await dialog.ShowDialog(this);
		}

		private void ClearButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
		{
			if (diagramView?.Diagram == null) return;

			diagramView.Diagram.ClearAll();
			idCounter = 1;
		}

		private void SimulateButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
		{
			if (diagramView?.Diagram == null) return;

			var simulateButton = this.FindControl<Button>("SimulateButton");

			if (!CircuitSimulator.getSimulationRunning())
			{
				if (simulateButton != null) simulateButton.Content = "Stop";

				//Lock UI interactions while simulation runs
				SetSimulationLockState(true);

				CircuitSimulator.RunSimulation(diagramView.Diagram);
			}
			else
			{
				if (simulateButton != null) simulateButton.Content = "Simulate";
				CircuitSimulator.StopSimulation(diagramView.Diagram);

				//Restore UI interactions when simulation stops
				SetSimulationLockState(false);
			}
		}

		private void SetSimulationLockState(bool isLocked)
		{
			Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
			{
				//Disable Toolbox
				var itemListComponents = this.FindControl<MindFusion.Diagramming.Avalonia.ItemListView>("itemListComponents");
				if (itemListComponents != null) itemListComponents.IsEnabled = !isLocked;

				//Disable Save, Load, Clear buttons
				var saveButton = this.FindControl<Button>("SaveButton");
				var loadButton = this.FindControl<Button>("LoadButton");
				var clearButton = this.FindControl<Button>("ClearButton");

				if (saveButton != null) saveButton.IsEnabled = !isLocked;
				if (loadButton != null) loadButton.IsEnabled = !isLocked;
				if (clearButton != null) clearButton.IsEnabled = !isLocked;

				//Disable Property Panel edits
				var propertyPanel = this.FindControl<StackPanel>("PropertyPanel");
				if (propertyPanel != null) propertyPanel.IsEnabled = !isLocked;

				//Lock Diagram Interactivity (No moving, rotating via UI, deleting, or modifying links)
				if (diagramView?.Diagram != null)
				{
					foreach (var node in diagramView.Diagram.Nodes)
					{
						node.Locked = isLocked;
					}

					foreach (var link in diagramView.Diagram.Links)
					{
						link.Locked = isLocked;
					}
				}
			});
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			base.OnKeyDown(e);

			if (e.Key == Key.T)
			{
				RunDiagnostics();
				e.Handled = true;
			}

			if (e.Key == Key.R && diagramView?.Diagram != null)
			{
				bool isShift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
				float angleStep = isShift ? -90f : 90f;

				var selectedItems = diagramView.Diagram.Selection.Items;
				if (selectedItems.Count == 1 && selectedItems[0] is ShapeNode shapeNode)
				{
					shapeNode.RotationAngle = (shapeNode.RotationAngle + angleStep) % 360;
					e.Handled = true;
				}
			}
		}

		private void SetupToolboxComponents()
		{
			var itemListComponents = this.FindControl<MindFusion.Diagramming.Avalonia.ItemListView>("itemListComponents");
			if (itemListComponents == null) return;

			//Ensure link routing is enabled globally on the active diagram
			if (diagramView?.Diagram != null)
			{
				diagramView.Diagram.RouteLinks = true;
			}

			itemListComponents.Items.Clear();
			itemListComponents.IconSize = new Avalonia.Size(50, 50);

			//Define standard circuit anchor points (e.g., Left/Right terminals or Top/Bottom)
			var standardAnchorPattern = new AnchorPattern(new[]
			{
				new AnchorPoint(0, 50, true, true),   //Left terminal
                new AnchorPoint(100, 50, true, true), //Right terminal
                new AnchorPoint(50, 0, true, true),   //Top terminal
                new AnchorPoint(50, 100, true, true)  //Bottom terminal
            });

			void AddComponent(string label, ComponentData data)
			{
				var template = new ShapeNode
				{
					Image = data.ComponentImage,
					Text = label,
					Tag = data,
					Bounds = new Avalonia.Rect(0, 0, 100, 100),
					AnchorPattern = standardAnchorPattern
				};
				MindFusion.Diagramming.Avalonia.ItemListView.SetLabel(template, label);
				itemListComponents.Items.Add(template);
			}

			AddComponent("Battery", new BatteryData(0));
			AddComponent("Resistor", new ResistorData(0));
			AddComponent("LED", new LEDData(0));
			AddComponent("Light Bulb", new LightBulbData(0));
			AddComponent("Capacitor", new CapacitorData(0));
			AddComponent("Transistor", new TransistorData(0));
		}

		private void Diagram_NodeCreated(object? sender, NodeEventArgs e)
		{
			if (e.Node is ShapeNode shapeNode)
			{
				ComponentData freshData = null;

				//If it came from the toolbox, its Tag is a shared template instance
				if (shapeNode.Tag is ComponentData templateData)
				{
					//Instantiate a brand-new unique object based on the component type
					freshData = templateData.ClassName switch
					{
						"Resistor" => new ResistorData(idCounter++),
						"Capacitor" => new CapacitorData(idCounter++),
						"LED" => new LEDData(idCounter++),
						"LightBulb" => new LightBulbData(idCounter++),
						"Battery" => new BatteryData(idCounter++),
						"Transistor" => new TransistorData(idCounter++),
						_ => null
					};

					if (freshData != null)
					{
						//Copy custom properties if they were modified on the template
						freshData.CustomProperties = (double[])templateData.CustomProperties.Clone();
						shapeNode.Tag = freshData;
					}
				}

				//Apply proper anchor patterns
				if (shapeNode.Tag is ComponentData data)
				{
					shapeNode.AnchorPattern = data.NodeAnchorPoints;
				}
			}
		}

		//Handle Selection Changes to update the Property Panel
		private void Diagram_SelectionChanged(object? sender, EventArgs e)
		{
			var propertyPanel = this.FindControl<StackPanel>("PropertyPanel");
			if (propertyPanel == null) return;

			//Clear existing dynamic property fields (keeping the title TextBlock)
			propertyPanel.Children.Clear();
			propertyPanel.Children.Add(new TextBlock { Text = "Properties", FontWeight = Avalonia.Media.FontWeight.Bold });

			if (diagramView?.Diagram?.Selection.Items.Count == 1 &&
				diagramView.Diagram.Selection.Items[0] is ShapeNode selectedNode &&
				selectedNode.Tag is ComponentData componentData)
			{
				//Instantiate the correct property adapter based on the component type
				object? adapter = componentData.ClassName switch
				{
					"Resistor" => new ResistorPropertyAdapter(componentData),
					"Capacitor" => new CapacitorPropertyAdapter(componentData),
					"LED" => new LEDPropertyAdapter(componentData),
					"LightBulb" => new LightBulbPropertyAdapter(componentData),
					"Battery" => new BatteryPropertyAdapter(componentData),
					"Transistor" => new TransistorPropertyAdapter(componentData),
					_ => null
				};

				if (adapter != null)
				{
					RenderAdapterProperties(adapter, propertyPanel);
				}
			}
		}

		//Helper to dynamically generate UI controls for the adapter's properties
		private void RenderAdapterProperties(object adapter, StackPanel panel)
		{
			var type = adapter.GetType();
			foreach (var prop in type.GetProperties())
			{
				//Read attributes like DisplayName or ReadOnly if needed
				var displayNameAttr = prop.GetCustomAttribute<System.ComponentModel.DisplayNameAttribute>();
				string labelText = displayNameAttr != null ? displayNameAttr.DisplayName : prop.Name;

				var label = new TextBlock { Text = labelText, Margin = new Avalonia.Thickness(0, 5, 0, 0) };
				panel.Children.Add(label);

				var textBox = new TextBox
				{
					Text = prop.GetValue(adapter)?.ToString() ?? "",
					IsReadOnly = prop.GetCustomAttribute<System.ComponentModel.ReadOnlyAttribute>()?.IsReadOnly ?? false
				};

				//If not read-only, hook up editing back to the underlying ComponentData
				if (!textBox.IsReadOnly && prop.CanWrite)
				{
					textBox.TextChanged += (s, e) =>
					{
						if (double.TryParse(textBox.Text, out double parsedValue))
						{
							prop.SetValue(adapter, parsedValue);
						}
					};
				}

				panel.Children.Add(textBox);
			}
		}

		//Make sure to call this helper after loading a circuit file too!
		private void PostLoadAnchorFix()
		{
			if (diagramView?.Diagram?.Nodes == null) return;
			foreach (var node in diagramView.Diagram.Nodes)
			{
				if (node is ShapeNode shapeNode && shapeNode.Tag is ComponentData data)
				{
					shapeNode.AnchorPattern = data.NodeAnchorPoints;
				}
			}
		}
	}
}
