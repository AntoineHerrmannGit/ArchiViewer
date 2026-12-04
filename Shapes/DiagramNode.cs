using ArchiViewer.Colors;
using ArchiViewer.Fillings;
using ArchiViewer.Shapes;

namespace Models.Shapes;

public sealed class DiagramNode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "Nouvelle forme";
    public DiagramShapeKind Shape { get; set; } = DiagramShapeKind.Rectangle;
    public double X { get; set; } = 120;
    public double Y { get; set; } = 120;
    public double Width { get; set; } = 180;
    public double Height { get; set; } = 100;
    public DiagramTextAlignment TextAlignment { get; set; } = DiagramTextAlignment.Left;
    public ColorEnum FillColor { get; set; } = ColorEnum.Transparent;
    public ColorEnum? TextColor { get; set; }
    public ColorEnum BorderColor { get; set; } = ColorEnum.Blue;
    public LineStyle BorderStyle { get; set; } = LineStyle.Solid;
    public int BorderThickness { get; set; } = 2;
    public FillingStyle Filling { get; set; } = FillingStyle.Solid;
    public int LayerOrder { get; set; }
    public Guid? GroupId { get; set; }
    public byte[]? ImageData { get; set; }
}
