using System.Collections.Generic;

public class CircuitSaveData
{
    public List<SavedComponent> Components { get; set; } = new List<SavedComponent>();
    public List<SavedLink> Links { get; set; } = new List<SavedLink>();
}

public class SavedComponent
{
    public int UniqueId { get; set; }
    public string ClassName { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public float RotationAngle { get; set; } 
    public double[] CustomProperties { get; set; }
}

public class SavedLink
{
    public int OriginComponentId { get; set; }
    public int OriginAnchorIndex { get; set; }
    public int DestComponentId { get; set; }
    public int DestAnchorIndex { get; set; }
}