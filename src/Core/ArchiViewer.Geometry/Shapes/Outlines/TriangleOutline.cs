using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Triangle, pointe en haut.</summary>
public sealed class TriangleOutline : ProportionalOutline
{
    protected override PathFigure2D CreateRawFigure() =>
        Polygon(new Point2D(0.5, 0), new Point2D(1, 1), new Point2D(0, 1));
}
