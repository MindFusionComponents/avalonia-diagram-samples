using MindFusion.Diagramming.Avalonia;
using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Threading;

namespace CircuitDesigner
{
    public class CircuitSimulator
    {
        private static bool simulationRunning = false;
        private static SimulationSnapshot currentSnapshot;

        //A plain data container so the background thread never touches UI ShapeNodes directly
        public class SimulationSnapshot
        {
            public List<ComponentRuntimeData> Components { get; set; } = new List<ComponentRuntimeData>();
            public List<CircuitJunction> Junctions { get; set; } = new List<CircuitJunction>();
            public Diagram TargetDiagram { get; set; }
        }

        public class ComponentRuntimeData
        {
            public ShapeNode NodeRef { get; set; } //Reference kept safely for UI thread callbacks
            public ComponentData Data { get; set; }
            public string ClassName => Data.ClassName;
            public double[] CustomProperties => Data.CustomProperties;
            public int NegativeTerminalIndex { get; set; }
            public int PositiveTerminalIndex { get; set; }
            public int[] TerminalIndices { get; set; }
        }

        public class CircuitJunction
        {
            public int Id { get; set; }
            public List<(object Node, int AnchorIndex)> ConnectedTerminals = new List<(object Node, int AnchorIndex)>();
            public List<DiagramLink> ConnectedLinks = new List<DiagramLink>();
        }

        public static void setSimulationRunning(bool flag)
        {
            simulationRunning = flag;
            System.Diagnostics.Debug.WriteLine("Simulation Running set to: " + simulationRunning);
        }

        public static bool getSimulationRunning()
        {
            return simulationRunning;
        }

        public static void StopSimulation(Diagram diagram)
        {
            setSimulationRunning(false);

            Dispatcher.UIThread.Invoke(() =>
            {
                foreach (DiagramLink dl in diagram.Links)
                {
                    if (dl != null)
                    {
                        dl.Text = "";
                    }
                }

                if (currentSnapshot?.Components != null)
                {
                    foreach (var comp in currentSnapshot.Components)
                    {
                        comp.Data.Deactivate(comp.NodeRef);
                    }
                }

            currentSnapshot = null;
            });
}

        public static void RunSimulation(Diagram diagram)
        {
            ShapeNode batteryNode = null;
            foreach (DiagramItem item in diagram.Nodes)
            {
                if (item is ShapeNode shapeNode && shapeNode.Tag is ComponentData data)
                {
                    if (data.ClassName == "Battery")
                    {
                        batteryNode = shapeNode;
                        break;
                    }
                }
            }

            if (batteryNode == null)
            {
                System.Diagnostics.Debug.WriteLine("No battery found in the circuit.");
                return;
            }

            //Map network using UI thread access
            var (foundNodes, foundLinks) = MapOutCircuitNetwork(batteryNode);

            //Convert UI ShapeNodes into plain runtime data structs
            var runtimeComponents = foundNodes.Select(node => new ComponentRuntimeData
            {
                NodeRef = node,
                Data = node.Tag as ComponentData
            }).ToList();

            //Identify Junctions
            List<CircuitJunction> junctions = IdentifyJunctions(foundLinks, runtimeComponents);

            if (junctions.Count == 0)
            {
                System.Diagnostics.Debug.WriteLine("No junctions found.");
                return;
            }

            //Bind terminal indices
            foreach (var comp in runtimeComponents)
            {
                if (comp.ClassName != "Transistor")
                {
                    comp.NegativeTerminalIndex = GetJunctionIndexOfTerminal(comp, 0, junctions);
                    comp.PositiveTerminalIndex = GetJunctionIndexOfTerminal(comp, 1, junctions);
                }
            }

            currentSnapshot = new SimulationSnapshot
            {
                Components = runtimeComponents,
                Junctions = junctions,
                TargetDiagram = diagram
            };

            System.Diagnostics.Debug.WriteLine($"Simulation initialized with {runtimeComponents.Count} components and {junctions.Count} junctions.");

            StartSimulationLoop();
        }

        private static (List<ShapeNode> Components, List<DiagramLink> Links) MapOutCircuitNetwork(ShapeNode startNode)
        {
            var visitedComponents = new HashSet<ShapeNode>();
            var collectedLinks = new HashSet<DiagramLink>();
            var queue = new Queue<ShapeNode>();

            queue.Enqueue(startNode);
            visitedComponents.Add(startNode);

            while (queue.Count > 0)
            {
                ShapeNode currentNode = queue.Dequeue();

                foreach (DiagramLink link in currentNode.GetAllLinks())
                {
                    if (!collectedLinks.Contains(link))
                    {
                        collectedLinks.Add(link);

                        ShapeNode neighborNode = (link.Origin == currentNode)
                            ? link.Destination as ShapeNode
                            : link.Origin as ShapeNode;

                        if (neighborNode != null && !visitedComponents.Contains(neighborNode))
                        {
                            visitedComponents.Add(neighborNode);
                            queue.Enqueue(neighborNode);
                        }
                    }
                }
            }

            return (visitedComponents.ToList(), collectedLinks.ToList());
        }

        private static List<CircuitJunction> IdentifyJunctions(List<DiagramLink> links, List<ComponentRuntimeData> components)
        {
            var junctions = new List<CircuitJunction>();
            int junctionIdCounter = 1;
            //Use object to support both component ShapeNodes and intermediate routing nodes
            var terminalToJunctionMap = new Dictionary<(object Node, int AnchorIndex), CircuitJunction>();

            foreach (var link in links)
            {
                if (link.Origin == null || link.Destination == null)
                    continue;

                var originNode = link.Origin;
                int originAnchor = link.OriginAnchor;

                var destNode = link.Destination;
                int destAnchor = link.DestinationAnchor;

                CircuitJunction targetJunction = null;

                bool originHasJunction = terminalToJunctionMap.ContainsKey((originNode, originAnchor));
                bool destHasJunction = terminalToJunctionMap.ContainsKey((destNode, destAnchor));

                if (originHasJunction && destHasJunction)
                {
                    var j1 = terminalToJunctionMap[(originNode, originAnchor)];
                    var j2 = terminalToJunctionMap[(destNode, destAnchor)];

                    if (j1 != j2)
                    {
                        j1.ConnectedLinks.AddRange(j2.ConnectedLinks);
                        j1.ConnectedLinks = j1.ConnectedLinks.Distinct().ToList();

                        j1.ConnectedTerminals.AddRange(j2.ConnectedTerminals);
                        j1.ConnectedTerminals = j1.ConnectedTerminals.Distinct().ToList();

                        foreach (var term in j2.ConnectedTerminals)
                        {
                            terminalToJunctionMap[term] = j1;
                        }
                        junctions.Remove(j2);
                    }
                    targetJunction = j1;
                }
                else if (originHasJunction)
                {
                    targetJunction = terminalToJunctionMap[(originNode, originAnchor)];
                }
                else if (destHasJunction)
                {
                    targetJunction = terminalToJunctionMap[(destNode, destAnchor)];
                }
                else
                {
                    targetJunction = new CircuitJunction { Id = junctionIdCounter++ };
                    junctions.Add(targetJunction);
                }

                if (!targetJunction.ConnectedLinks.Contains(link))
                {
                    targetJunction.ConnectedLinks.Add(link);
                }

                var originTerm = (originNode, originAnchor);
                if (!targetJunction.ConnectedTerminals.Contains(originTerm))
                {
                    targetJunction.ConnectedTerminals.Add(originTerm);
                    terminalToJunctionMap[originTerm] = targetJunction;
                }

                var destTerm = (destNode, destAnchor);
                if (!targetJunction.ConnectedTerminals.Contains(destTerm))
                {
                    targetJunction.ConnectedTerminals.Add(destTerm);
                    terminalToJunctionMap[destTerm] = targetJunction;
                }
            }

            return junctions;
        }

        private static int GetJunctionIndexOfTerminal(ComponentRuntimeData targetComponent, int targetAnchorIndex, List<CircuitJunction> junctions)
        {
            for (int i = 0; i < junctions.Count; i++)
            {
                foreach (var term in junctions[i].ConnectedTerminals)
                {
                    if (term.Node is ShapeNode shapeNode && shapeNode == targetComponent.NodeRef && term.AnchorIndex == targetAnchorIndex)
                    {
                        return i;
                    }
                }
            }
            return -1;
        }

        public static void RunSimulationTick(SimulationSnapshot snapshot)
        {
            if (!simulationRunning) return;

            var junctions = snapshot.Junctions;
            var components = snapshot.Components;

            int n = junctions.Count;
            if (n == 0) return;

            int batteryCount = components.Count(c => c.ClassName == "Battery");
            int totalSize = n + batteryCount;

            double[] solvedVoltages = new double[totalSize];

            int maxIterations = 5;
            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                double[,] matrixA = new double[totalSize, totalSize];
                double[] matrixB = new double[totalSize];
                int latestBatteryIndex = n;
                int currentGroundNodeIndex = 0;

                //Find Ground (Battery negative terminal)
                foreach (var comp in components)
                {
                    if (comp.ClassName == "Battery")
                    {
                        int negIndex = GetJunctionIndexOfTerminal(comp, 0, junctions);
                        if (negIndex != -1)
                        {
                            currentGroundNodeIndex = negIndex;
                            break;
                        }
                    }
                }

                //Fill Battery stencils
                foreach (var comp in components)
                {
                    if (comp.ClassName == "Battery")
                    {
                        int negativeNode = GetJunctionIndexOfTerminal(comp, 0, junctions);
                        int positiveNode = GetJunctionIndexOfTerminal(comp, 1, junctions);
                        if (negativeNode == -1 || positiveNode == -1) continue;

                        int bIndex = latestBatteryIndex++;
                        matrixA[bIndex, bIndex] = 1e-8;

                        if (positiveNode != currentGroundNodeIndex)
                        {
                            matrixA[bIndex, positiveNode] = 1;
                            matrixA[positiveNode, bIndex] = 1;
                        }
                        if (negativeNode != currentGroundNodeIndex)
                        {
                            matrixA[bIndex, negativeNode] = -1;
                            matrixA[negativeNode, bIndex] = -1;
                        }

                        double voltageValue = comp.CustomProperties.Length > 0 ? comp.CustomProperties[0] : 9.0;
                        matrixB[bIndex] = voltageValue;
                    }
                }

                //Fill Resistor stencils
                foreach (var comp in components)
                {
                    if (comp.ClassName == "Resistor")
                    {
                        double resistanceValue = comp.CustomProperties.Length > 0 ? comp.CustomProperties[0] : 100;
                        if (resistanceValue == 0) resistanceValue = 1e-8;
                        double conductance = 1.0 / resistanceValue;

                        int negativeNode = GetJunctionIndexOfTerminal(comp, 0, junctions);
                        int positiveNode = GetJunctionIndexOfTerminal(comp, 1, junctions);
                        if (positiveNode == -1 || negativeNode == -1) continue;

                        if (positiveNode != currentGroundNodeIndex) matrixA[positiveNode, positiveNode] += conductance;
                        if (negativeNode != currentGroundNodeIndex) matrixA[negativeNode, negativeNode] += conductance;

                        if (positiveNode != currentGroundNodeIndex && negativeNode != currentGroundNodeIndex)
                        {
                            matrixA[positiveNode, negativeNode] -= conductance;
                            matrixA[negativeNode, positiveNode] -= conductance;
                        }
                    }
                }

                //Fill Capacitor stencils
                foreach (var comp in components)
                {
                    if (comp.ClassName == "Capacitor")
                    {
                        double capacitanceInMicroFarads = comp.CustomProperties.Length > 0 ? comp.CustomProperties[0] : 100.0;
                        double capacitanceInFarads = capacitanceInMicroFarads * 1e-6;
                        double deltaT = 1;
                        double Geq = capacitanceInFarads / deltaT;

                        int negativeNode = GetJunctionIndexOfTerminal(comp, 0, junctions);
                        int positiveNode = GetJunctionIndexOfTerminal(comp, 1, junctions);
                        if (positiveNode == -1 || negativeNode == -1) continue;

                        double vLast = 0.0;
                        if (comp.Data is CapacitorData capData)
                        {
                            vLast = capData.LastVoltage;
                        }
                        double Ieq = vLast * Geq;

                        if (positiveNode != currentGroundNodeIndex) matrixA[positiveNode, positiveNode] += Geq;
                        if (negativeNode != currentGroundNodeIndex) matrixA[negativeNode, negativeNode] += Geq;

                        if (positiveNode != currentGroundNodeIndex && negativeNode != currentGroundNodeIndex)
                        {
                            matrixA[positiveNode, negativeNode] -= Geq;
                            matrixA[negativeNode, positiveNode] -= Geq;
                        }

                        if (positiveNode != currentGroundNodeIndex) matrixB[positiveNode] += Ieq;
                        if (negativeNode != currentGroundNodeIndex) matrixB[negativeNode] -= Ieq;
                    }
                }

                //Fill LED / Lightbulb stencils
                foreach (var comp in components)
                {
                    if (comp.ClassName == "LED" || comp.ClassName == "LightBulb")
                    {
                        double resistanceValue = 10;
                        double conductance = 1.0 / resistanceValue;

                        int negativeNode = GetJunctionIndexOfTerminal(comp, 0, junctions);
                        int positiveNode = GetJunctionIndexOfTerminal(comp, 1, junctions);
                        if (positiveNode == -1 || negativeNode == -1) continue;

                        if (positiveNode != currentGroundNodeIndex) matrixA[positiveNode, positiveNode] += conductance;
                        if (negativeNode != currentGroundNodeIndex) matrixA[negativeNode, negativeNode] += conductance;

                        if (positiveNode != currentGroundNodeIndex && negativeNode != currentGroundNodeIndex)
                        {
                            matrixA[positiveNode, negativeNode] -= conductance;
                            matrixA[negativeNode, positiveNode] -= conductance;
                        }
                    }
                }

                //Fill Transistor stencils
                foreach (var comp in components)
                {
                    if (comp.ClassName == "Transistor")
                    {
                        int nodeBase = GetJunctionIndexOfTerminal(comp, 0, junctions);
                        int nodeCollector = GetJunctionIndexOfTerminal(comp, 1, junctions);
                        int nodeEmitter = GetJunctionIndexOfTerminal(comp, 2, junctions);

                        double baseVoltage = (nodeBase >= 0 && nodeBase < solvedVoltages.Length) ? solvedVoltages[nodeBase] : 0.0;
                        double collectorVoltage = (nodeCollector >= 0 && nodeCollector < solvedVoltages.Length) ? solvedVoltages[nodeCollector] : 0.0;
                        double emitterVoltage = (nodeEmitter >= 0 && nodeEmitter < solvedVoltages.Length) ? solvedVoltages[nodeEmitter] : 0.0;

                        double beta = comp.CustomProperties.Length > 0 ? comp.CustomProperties[0] : 25;
                        double threshold = comp.CustomProperties.Length > 1 ? comp.CustomProperties[1] : 0.7;
                        double satResistance = comp.CustomProperties.Length > 2 ? comp.CustomProperties[2] : 2;
                        if (satResistance <= 0) satResistance = 1e-8;

                        double vBE = baseVoltage - emitterVoltage;
                        double vCE = collectorVoltage - emitterVoltage;

                        string mode = "Cutoff";
                        if (vBE >= threshold)
                        {
                            mode = (vCE > 0.2) ? "Active" : "Saturation";
                        }

                        double G_be = 0.0000001;
                        double G_ce = 0.0000001;
                        double maxConductance = 1.0 / satResistance;

                        if (mode == "Saturation")
                        {
                            G_be = 0.1;
                            G_ce = maxConductance;
                        }
                        else if (mode == "Active")
                        {
                            G_be = 0.1;
                            double calculatedCe = (vBE - threshold) * beta;
                            G_ce = Math.Clamp(calculatedCe, 0.0000001, maxConductance);
                        }

                        if (nodeBase >= 0 && nodeEmitter >= 0 && nodeBase != nodeEmitter)
                        {
                            if (nodeBase != currentGroundNodeIndex) matrixA[nodeBase, nodeBase] += G_be;
                            if (nodeEmitter != currentGroundNodeIndex) matrixA[nodeEmitter, nodeEmitter] += G_be;
                            if (nodeBase != currentGroundNodeIndex && nodeEmitter != currentGroundNodeIndex)
                            {
                                matrixA[nodeBase, nodeEmitter] -= G_be;
                                matrixA[nodeEmitter, nodeBase] -= G_be;
                            }
                        }

                        if (nodeCollector >= 0 && nodeEmitter >= 0 && nodeCollector != nodeEmitter)
                        {
                            if (nodeCollector != currentGroundNodeIndex) matrixA[nodeCollector, nodeCollector] += G_ce;
                            if (nodeEmitter != currentGroundNodeIndex) matrixA[nodeEmitter, nodeEmitter] += G_ce;
                            if (nodeCollector != currentGroundNodeIndex && nodeEmitter != currentGroundNodeIndex)
                            {
                                matrixA[nodeCollector, nodeEmitter] -= G_ce;
                                matrixA[nodeEmitter, nodeCollector] -= G_ce;
                            }
                        }
                    }
                }

                solvedVoltages = MatrixSolver.SolveMatrix(matrixA, matrixB);

                //Update Capacitor voltages
                foreach (var comp in components)
                {
                    if (comp.ClassName == "Capacitor")
                    {
                        int negativeNode = GetJunctionIndexOfTerminal(comp, 0, junctions);
                        int positiveNode = GetJunctionIndexOfTerminal(comp, 1, junctions);
                        if (positiveNode == -1 || negativeNode == -1) continue;

                        double vCurrentPositive = (positiveNode >= 0 && positiveNode < solvedVoltages.Length) ? solvedVoltages[positiveNode] : 0.0;
                        double vCurrentNegative = (negativeNode >= 0 && negativeNode < solvedVoltages.Length) ? solvedVoltages[negativeNode] : 0.0;

                        if (comp.Data is CapacitorData cData)
                        {
                            cData.LastVoltage = vCurrentPositive - vCurrentNegative;
                        }
                    }
                }
            }

            //Safely push results back to UI thread
            Dispatcher.UIThread.Invoke(() =>
            {
                if (!simulationRunning) return;

                foreach (var comp in components)
                {
                    if (comp.ClassName == "LED" || comp.ClassName == "LightBulb")
                    {
                        int nodeNegative = GetJunctionIndexOfTerminal(comp, 0, junctions);
                        int nodePositive = GetJunctionIndexOfTerminal(comp, 1, junctions);

                        double negativeVoltage = (nodeNegative >= 0 && nodeNegative < solvedVoltages.Length) ? solvedVoltages[nodeNegative] : 0.0;
                        double positiveVoltage = (nodePositive >= 0 && nodePositive < solvedVoltages.Length) ? solvedVoltages[nodePositive] : 0.0;

                        double voltageDrop = negativeVoltage - positiveVoltage;
                        comp.Data.CheckActivation(voltageDrop, comp.NodeRef);
                    }
                }

                foreach (DiagramLink dl in snapshot.TargetDiagram.Links)
                {
                    if (dl == null) continue;

                    CircuitJunction targetJunction = junctions.Find(j => j.ConnectedLinks.Contains(dl));

                    //Match the link if either its Origin or Destination node matches any terminal in the junction
                    if (targetJunction == null)
                    {
                        var originNode = dl.Origin as ShapeNode;
                        var destNode = dl.Destination as ShapeNode;

                        targetJunction = junctions.Find(j => 
                            j.ConnectedTerminals.Any(t => t.Node is ShapeNode sn && (sn == originNode || sn == destNode))
                        );
                    }

                    //Fallback for single-component standalone loops: grab the first valid junction index connected to either endpoint node
                    if (targetJunction == null && junctions.Count > 0)
                    {
                        var originNode = dl.Origin as ShapeNode;
                        targetJunction = junctions.FirstOrDefault(j => 
                            j.ConnectedTerminals.Any(t => t.Node is ShapeNode sn && sn == originNode)
                        ) ?? junctions[0];
                    }

                    if (targetJunction != null)
                    {
                        int jIndex = junctions.IndexOf(targetJunction);
                        double vOrigin = (jIndex >= 0 && jIndex < solvedVoltages.Length) ? solvedVoltages[jIndex] : 0.0;
                        
                        System.Diagnostics.Debug.WriteLine($"Junction {jIndex} voltage: {vOrigin:F2}V");
                        dl.Text = $"{vOrigin:F2}V";
                    }
                    else
                    {
                        dl.Text = "0.00V";
                    }
                }
                    
            });
        }

        public static void StartSimulationLoop()
        {
            if (currentSnapshot == null)
            {
                System.Diagnostics.Debug.WriteLine("Error: Cannot start simulation because snapshot is null.");
                return;
            }

            setSimulationRunning(true);

            System.Threading.Tasks.Task.Run(() =>
            {
                while (getSimulationRunning())
                {
                    RunSimulationTick(currentSnapshot);
                    System.Threading.Thread.Sleep(1000);
                }
            });
        }
    }
}