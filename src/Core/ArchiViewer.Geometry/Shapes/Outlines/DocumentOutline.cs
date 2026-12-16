using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Document : rectangle au bord inférieur ondulé.</summary>
public sealed class DocumentOutline : ProportionalOutline
{
    protected override PathFigure2D CreateRawFigure() => new(new Point2D(0, 0),
    [
        new LineSegment2D(new Point2D(1, 0)),
        new LineSegment2D(new Point2D(1, 0.85)),
        new CubicBezierSegment2D(new Point2D(0.72, 0.68), new Point2D(0.3, 1.02), new Point2D(0, 0.88))
    ], IsClosed: true);
}
