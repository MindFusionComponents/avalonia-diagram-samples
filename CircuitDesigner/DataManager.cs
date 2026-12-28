using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MindFusion.Diagramming.Avalonia;
using Avalonia.Media;

namespace CircuitDesigner
{
    public static class DataManager
    {
        public static void SaveCircuit(Diagram diagram, string filePath)
        {
            var saveData = new CircuitSaveData();

            foreach (var node in diagram.Nodes)
            {
                if (node is ShapeNode shapeNode && shapeNode.Tag is ComponentData data)
                {
                    saveData.Components.Add(new SavedComponent
                    {
                        UniqueId = data.UniqueId,
                        ClassName = data.ClassName,
                        X = (float)shapeNode.Bounds.X,
                        Y = (float)shapeNode.Bounds.Y,
                        Width = (float)shapeNode.Bounds.Width,
                        Height = (float)shapeNode.Bounds.Height,
                        RotationAngle = (float)shapeNode.RotationAngle, 
                        CustomProperties = data.CustomProperties
                    });
                }
            }

            foreach (var link in diagram.Links)
            {
                if (link.Origin is ShapeNode originNode && originNode.Tag is ComponentData originData &&
                    link.Destination is ShapeNode destNode && destNode.Tag is ComponentData destData)
                {
                    saveData.Links.Add(new SavedLink
                    {
                        OriginComponentId = originData.UniqueId,
                        OriginAnchorIndex = link.OriginAnchor,
                        DestComponentId = destData.UniqueId,
                        DestAnchorIndex = link.DestinationAnchor
                    });
                }
            }

            var options = new JsonSerializerOptions { WriteIndented = true };
            string jsonString = JsonSerializer.Serialize(saveData, options);
            File.WriteAllText(filePath, jsonString);
        }

        public static int LoadCircuit(Diagram diagram, string filePath)
        {
            int highestId = 1;
            if (!File.Exists(filePath)) return 1;

            string jsonString = File.ReadAllText(filePath);
            var saveData = JsonSerializer.Deserialize<CircuitSaveData>(
                jsonString,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (saveData == null) return 1;
            if (saveData.Components == null || saveData.Links == null)
            {
                throw new InvalidDataException("The circuit file must contain component and link lists.");
            }

            var componentsToLoad = new List<(SavedComponent Saved, ComponentData Data)>();
            var componentIds = new HashSet<int>();

            foreach (var savedComp in saveData.Components)
            {
                if (savedComp == null)
                {
                    throw new InvalidDataException("The circuit file contains a null component.");
                }
                if (!componentIds.Add(savedComp.UniqueId))
                {
                    throw new InvalidDataException($"Duplicate component ID '{savedComp.UniqueId}'.");
                }

                ComponentData data = savedComp.ClassName switch
                {
                    "Battery" => new BatteryData(savedComp.UniqueId),
                    "Resistor" => new ResistorData(savedComp.UniqueId),
                    "Capacitor" => new CapacitorData(savedComp.UniqueId),
                    "LED" => new LEDData(savedComp.UniqueId),
                    "LightBulb" => new LightBulbData(savedComp.UniqueId),
                    "Transistor" => new TransistorData(savedComp.UniqueId),
                    _ => throw new InvalidDataException(
                        $"Unsupported component type '{savedComp.ClassName ?? "(missing)"}'.")
                };

                if (savedComp.CustomProperties != null)
                {
                    data.CustomProperties = savedComp.CustomProperties;
                }

                componentsToLoad.Add((savedComp, data));
            }

            foreach (var savedLink in saveData.Links)
            {
                if (savedLink == null ||
                    !componentIds.Contains(savedLink.OriginComponentId) ||
                    !componentIds.Contains(savedLink.DestComponentId))
                {
                    throw new InvalidDataException("The circuit file contains a link to a missing component.");
                }
            }

            diagram.ClearAll();

            var idToNodeMap = new Dictionary<int, ShapeNode>();

            //Define a coordinate scale factor to bridge WinForms points/DPI to Avalonia DIPs

            float coordinateScaleFactor = 3f; 

            foreach (var (savedComp, data) in componentsToLoad)
            {
                //Scale positions and sizes proportionally from the old environment
                float finalX = savedComp.X * coordinateScaleFactor;
                float finalY = savedComp.Y * coordinateScaleFactor;
                float finalWidth = 100f; 
                float finalHeight = 100f;

                ShapeNode shapeNode = diagram.Factory.CreateShapeNode(
                    finalX, finalY, finalWidth, finalHeight
                );

                shapeNode.Shape = Shape.FromId("Rectangle");
                shapeNode.Image = data.ComponentImage;
                shapeNode.RotationAngle = savedComp.RotationAngle;
                shapeNode.AnchorPattern = data.NodeAnchorPoints;
                shapeNode.Tag = data;

                idToNodeMap[savedComp.UniqueId] = shapeNode;
                if (savedComp.UniqueId > highestId) { highestId = savedComp.UniqueId; }
            }

            foreach (var savedLink in saveData.Links)
            {
                if (idToNodeMap.ContainsKey(savedLink.OriginComponentId) &&
                    idToNodeMap.ContainsKey(savedLink.DestComponentId))
                {
                    ShapeNode originNode = idToNodeMap[savedLink.OriginComponentId];
                    ShapeNode destNode = idToNodeMap[savedLink.DestComponentId];

                    DiagramLink link = diagram.Factory.CreateDiagramLink(
                        originNode, savedLink.OriginAnchorIndex,
                        destNode, savedLink.DestAnchorIndex
                    );

                    link.Route();
                    link.HeadShape = null;
                    link.BaseShape = null;
                    link.Stroke = Brushes.Black;
                    link.StrokeThickness = 1f;
                }
            }
            return highestId + 1;
        }
    }
}