using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Lien affiché sur le canevas.</summary>
public sealed class EdgeViewModel(DiagramEdge edge) : CanvasItemViewModel
{
    public DiagramEdge Edge { get; } = edge;

    public override Guid Id => Edge.Id;

    /// <summary>Forme calculée ; null si le lien ne peut pas être dessiné.</summary>
    public EdgeShape? Shape { get; private set; }

    public string Label => Edge.Label;
    public bool HasLabel => !string.IsNullOrWhiteSpace(Edge.Label);
    public ColorEnum StrokeColor => Edge.StrokeColor;
    public LineStyle StrokeStyle => Edge.StrokeStyle;
    public double StrokeThickness => IsSelected ? 3 : 2;

    /// <summary>Centre du libellé.</summary>
    public Point2D LabelCenter => Shape?.LabelCenter ?? default;

    /// <summary>Poignées d’édition du tracé à afficher : celles d’un lien sélectionné, Manhattan ou spline.</summary>
    public IReadOnlyList<EdgeEditHandle> EditHandles =>
        IsSelected && Shape is { } shape && Edge.Routing is EdgeRouting.Manhattan or EdgeRouting.Spline
            ? shape.EditHandles
            : [];

    /// <summary>Poignées des deux extrémités du lien sélectionné, quel que soit son tracé.</summary>
    public IReadOnlyList<EdgeEndHandle> EndHandles =>
        IsSelected && Shape is { } shape
            ? [new EdgeEndHandle(true, shape.Figure.Start), new EdgeEndHandle(false, shape.Figure.Segments is [.., var last] ? last.End : shape.Figure.Start)]
            : [];

    public void Update(EdgeShape? shape)
    {
        Shape = shape;
        Refresh();
    }

    protected override long ComputeZIndex() => (long)Edge.LayerOrder * 2;

    protected override void OnSelectionChanged()
    {
        OnPropertyChanged(nameof(StrokeThickness));
        OnPropertyChanged(nameof(EditHandles));
        OnPropertyChanged(nameof(EndHandles));
    }
}
