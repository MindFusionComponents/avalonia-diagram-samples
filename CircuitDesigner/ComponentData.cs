using System;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using MindFusion.Diagramming.Avalonia;

namespace CircuitDesigner
{
    public abstract class ComponentData
    {
        public IImage ComponentImage { get; set; }
        public AnchorPattern NodeAnchorPoints { get; set; }
        public double[] CustomProperties { get; set; }
        public string ClassName { get; set; }
        public int UniqueId { get; set; }

        public virtual bool CheckActivation(double voltageDrop, DiagramNode diagramNode)
        {
            return false;
        }

        public virtual void Deactivate(DiagramNode diagramNode) { }
    }

    public class ResistorData : ComponentData
    {
        public ResistorData(int id)
        {
            UniqueId = id;
            ClassName = "Resistor";
            string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Icons", "resistorSchematic.png");
            ComponentImage = new Bitmap(path);

            AnchorPoint negativeTerminal = new AnchorPoint(50, 0); 
            negativeTerminal.Tag = "NegativeTerminal";

            AnchorPoint positiveTerminal = new AnchorPoint(50, 100); 
            positiveTerminal.Tag = "PositiveTerminal";

            NodeAnchorPoints = new AnchorPattern(new AnchorPoint[]
            {
                negativeTerminal,
                positiveTerminal
            });
            CustomProperties = new double[] { 100 };
        }
    }

    public class CapacitorData : ComponentData
    {
        public double LastVoltage { get; set; } = 0.0;
        public CapacitorData(int id)
        {
            UniqueId = id;
            ClassName = "Capacitor";
            string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Icons", "capacitorSchematic.png");
            ComponentImage = new Bitmap(path);

            AnchorPoint negativeTerminal = new AnchorPoint(0, 50); 
            negativeTerminal.Tag = "NegativeTerminal";

            AnchorPoint positiveTerminal = new AnchorPoint(100, 50);
            positiveTerminal.Tag = "PositiveTerminal";

            NodeAnchorPoints = new AnchorPattern(new AnchorPoint[]
            {
                negativeTerminal,
                positiveTerminal
            });
            CustomProperties = new double[] { 100 };
        }
    }

    public class LEDData : ComponentData
    {
        private Bitmap activeImage;
        private Bitmap inactiveImage;
        private bool isActivated = false;

        public LEDData(int id)
        {
            UniqueId = id;
            ClassName = "LED";

            inactiveImage = new Bitmap(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Icons", "ledInactiveSchematic.png"));
            activeImage = new Bitmap(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Icons", "ledActiveSchematic.png"));

            ComponentImage = inactiveImage; 

            AnchorPoint negativeTerminal = new AnchorPoint(0, 50);
            negativeTerminal.Tag = "NegativeTerminal";

            AnchorPoint positiveTerminal = new AnchorPoint(100, 50);
            positiveTerminal.Tag = "PositiveTerminal";

            NodeAnchorPoints = new AnchorPattern(new AnchorPoint[]
            {
                negativeTerminal,
                positiveTerminal
            });

            CustomProperties = new double[] { 2.0 };
        }

        public override bool CheckActivation(double voltageDrop, DiagramNode diagramNode)
        {
            double activationThreshold = CustomProperties[0];

            if (voltageDrop >= activationThreshold)
            {
                if (!isActivated)
                {
                    isActivated = true;
                    ComponentImage = activeImage;

                    Dispatcher.UIThread.Invoke(() =>
                    {
                        if (diagramNode is ShapeNode shapeNode)
                        {
                            shapeNode.Image = activeImage;
                        }
                    });
                    return true;
                }
            }
            else
            {
                if (isActivated)
                {
                    Deactivate(diagramNode);
                    return true;
                }
            }

            return false; 
        }

        public override void Deactivate(DiagramNode diagramNode)
        {
            isActivated = false;
            ComponentImage = inactiveImage;

            Dispatcher.UIThread.Invoke(() =>
            {
                if (diagramNode is ShapeNode shapeNode)
                {
                    shapeNode.Image = inactiveImage;
                }
            });
        }
    }

    public class LightBulbData : ComponentData
    {
        private Bitmap activeImage;
        private Bitmap inactiveImage;
        private bool isActivated = false;

        public LightBulbData(int id)
        {
            UniqueId = id;
            ClassName = "LightBulb";

            inactiveImage = new Bitmap(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Icons", "lightBulbInactiveSchematic.png"));
            activeImage = new Bitmap(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Icons", "lightBulbActiveSchematic.png"));

            ComponentImage = inactiveImage; 

            AnchorPoint negativeTerminal = new AnchorPoint(0, 50);
            negativeTerminal.Tag = "NegativeTerminal";

            AnchorPoint positiveTerminal = new AnchorPoint(100, 50);
            positiveTerminal.Tag = "PositiveTerminal";

            NodeAnchorPoints = new AnchorPattern(new AnchorPoint[]
            {
                negativeTerminal,
                positiveTerminal
            });

            CustomProperties = new double[] { 2.0 };
        }

        public override bool CheckActivation(double voltageDrop, DiagramNode diagramNode)
        {
            double activationThreshold = CustomProperties[0];
            
            if (voltageDrop < 0) { voltageDrop = -voltageDrop; }

            if (voltageDrop >= activationThreshold)
            {
                if (!isActivated)
                {
                    isActivated = true;
                    ComponentImage = activeImage;

                    Dispatcher.UIThread.Invoke(() =>
                    {
                        if (diagramNode is ShapeNode shapeNode)
                        {
                            shapeNode.Image = activeImage;
                        }
                    });
                    return true; 
                }
            }
            else
            {
                if (isActivated)
                {
                    Deactivate(diagramNode);
                    return true;
                }
            }

            return false; 
        }

        public override void Deactivate(DiagramNode diagramNode)
        {
            isActivated = false;
            ComponentImage = inactiveImage;

            Dispatcher.UIThread.Invoke(() =>
            {
                if (diagramNode is ShapeNode shapeNode)
                {
                    shapeNode.Image = inactiveImage;
                }
            });
        }
    }

    public class BatteryData : ComponentData
    {
        public BatteryData(int id)
        {
            UniqueId = id;
            ClassName = "Battery";
            string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Icons", "batterySchematic.png");
            ComponentImage = new Bitmap(path);

            AnchorPoint negativeTerminal = new AnchorPoint(50, 0); 
            negativeTerminal.Tag = "NegativeTerminal";

            AnchorPoint positiveTerminal = new AnchorPoint(50, 100); 
            positiveTerminal.Tag = "PositiveTerminal";

            NodeAnchorPoints = new AnchorPattern(new AnchorPoint[]
            {
                negativeTerminal,
                positiveTerminal
            });

            CustomProperties = new double[] { 9 };
        }
    }

    public class TransistorData : ComponentData
    {
        public TransistorData(int id)
        {
            UniqueId = id;
            ClassName = "Transistor";
            string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Icons", "transistorSchematic.png");
            ComponentImage = new Bitmap(path);

            AnchorPoint transistorBase = new AnchorPoint(0, 50);
            transistorBase.Tag = "Base";

            AnchorPoint collector = new AnchorPoint(61, 0);
            collector.Tag = "Collector";

            AnchorPoint emitter = new AnchorPoint(61, 100);
            emitter.Tag = "Emitter";

            NodeAnchorPoints = new AnchorPattern(new AnchorPoint[]
            {
                transistorBase,
                collector,
                emitter
            });

            CustomProperties = new double[] { 25, 0.7, 2 };
        }
    }
}