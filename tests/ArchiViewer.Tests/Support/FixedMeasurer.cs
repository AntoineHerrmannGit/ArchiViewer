using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Tests.Support;

/// <summary>Mesure des libellés de liens qui renvoie toujours la même taille.</summary>
internal sealed class FixedMeasurer(Size2D size) : IEdgeLabelMeasurer
{
    public Size2D? Measure(string? label) => EdgeLabelStyle.IsVisible(label) ? size : null;
}
