using Avalonia.Media;
using MindFusion.Diagramming.Avalonia;

namespace Tutorial4
{
	public class OrgChartNodeProperties : DiagramNodeProperties
	{
		internal string Title = "";
		internal string FullName = "";
		internal IImage? Image;
	}
}