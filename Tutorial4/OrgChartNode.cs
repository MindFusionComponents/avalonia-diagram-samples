using Avalonia;
using Avalonia.Media;
using MindFusion.Diagramming.Avalonia;
using System.Xml;

namespace Tutorial4
{
	// DataTemplate is in App.axaml
	public class OrgChartNode : TemplatedNode
	{
		public OrgChartNode()
		{
		}

		// Required for creating nodes by dragging them from the ItemListView
		public OrgChartNode(OrgChartNode prototype) : base(prototype)
		{
			Title = prototype.Title;
			FullName = prototype.FullName;
			Image = prototype.Image;
		}

		public string Title
		{
			get => GetValue(TitleProperty);
			set => SetValue(TitleProperty, value);
		}

		public static readonly StyledProperty<string> TitleProperty =
			AvaloniaProperty.Register<OrgChartNode, string>(nameof(Title), "");

		public string FullName
		{
			get => GetValue(FullNameProperty);
			set => SetValue(FullNameProperty, value);
		}

		public static readonly StyledProperty<string> FullNameProperty =
			AvaloniaProperty.Register<OrgChartNode, string>(nameof(FullName), "");

		public IImage? Image
		{
			get => GetValue(ImageProperty);
			set => SetValue(ImageProperty, value);
		}

		public static readonly StyledProperty<IImage?> ImageProperty =
			AvaloniaProperty.Register<OrgChartNode, IImage?>(nameof(Image), null);

		// serialization support for custom properties

		protected override void SaveToXml(XmlElement xmlElement, XmlPersistContext context)
		{
			base.SaveToXml(xmlElement, context);
			context.WriteString(Title, "Title", xmlElement);
			context.WriteString(FullName, "FullName", xmlElement);
			context.WriteImage(Image, "Image", xmlElement);
		}

		protected override void LoadFromXml(XmlElement xmlElement, XmlPersistContext context)
		{
			base.LoadFromXml(xmlElement, context);
			Title = context.ReadString("Title", xmlElement);
			FullName = context.ReadString("FullName", xmlElement);
			Image = context.ReadImage("Image", xmlElement);
		}

		// undo and redo support

		protected override DiagramItemProperties CreateProperties()
		{
			return new OrgChartNodeProperties();
		}

		protected override void SaveProperties(DiagramItemProperties props)
		{
			base.SaveProperties(props);

			var state = (OrgChartNodeProperties)props;
			state.Title = Title;
			state.FullName = FullName;
			state.Image = Image;
		}

		protected override void RestoreProperties(DiagramItemProperties props)
		{
			base.RestoreProperties(props);

			var state = (OrgChartNodeProperties)props;
			Title = state.Title;
			FullName = state.FullName;
			Image = state.Image;
		}
	}
}
