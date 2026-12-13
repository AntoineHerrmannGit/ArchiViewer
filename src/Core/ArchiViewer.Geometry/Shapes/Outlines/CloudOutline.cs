using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Nuage (Internet, service externe) : six bosses arrondies.</summary>
public sealed class CloudOutline : ProportionalOutline
{
    protected override PathFigure2D CreateRawFigure() => new(new Point2D(0.25, 0.85),
    [
        new CubicBezierSegment2D(new Point2D(0.05, 0.88), new Point2D(0, 0.6), new Point2D(0.12, 0.55)),
        new CubicBezierSegment2D(new Point2D(0.02, 0.45), new Point2D(0.12, 0.2), new Point2D(0.3, 0.28)),
        new CubicBezierSegment2D(new Point2D(0.35, 0), new Point2D(0.65, 0), new Point2D(0.68, 0.22)),
        new CubicBezierSegment2D(new Point2D(0.85, 0.1), new Point2D(1.02, 0.35), new Point2D(0.88, 0.5)),
        new CubicBezierSegment2D(new Point2D(1.02, 0.62), new Point2D(0.95, 0.95), new Point2D(0.72, 0.85)),
        new CubicBezierSegment2D(new Point2D(0.6, 1), new Point2D(0.38, 1), new Point2D(0.25, 0.85))
    ], IsClosed: true);
}
