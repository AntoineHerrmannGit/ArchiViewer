using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Hexagone, côtés plats en haut et en bas.</summary>
public sealed class HexagonOutline : ProportionalOutline
{
    protected override PathFigure2D CreateRawFigure() => Polygon(
        new Point2D(0.25, 0), new Point2D(0.75, 0), new Point2D(1, 0.5),
        new Point2D(0.75, 1), new Point2D(0.25, 1), new Point2D(0, 0.5));
}
