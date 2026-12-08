using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Suite continue de segments partant de <paramref name="Start"/>.</summary>
public sealed record PathFigure2D(Point2D Start, IReadOnlyList<PathSegment2D> Segments, bool IsClosed = false)
{
    /// <summary>Tous les points de la figure, points de contrôle compris (enveloppe des courbes).</summary>
    public IEnumerable<Point2D> GetControlPolygon()
    {
        yield return Start;
        foreach (var segment in Segments)
        {
            switch (segment)
            {
                case CubicBezierSegment2D cubic:
                    yield return cubic.Control1;
                    yield return cubic.Control2;
                    break;
                case QuadraticBezierSegment2D quadratic:
                    yield return quadratic.Control;
                    break;
            }
            yield return segment.End;
        }
    }
}
