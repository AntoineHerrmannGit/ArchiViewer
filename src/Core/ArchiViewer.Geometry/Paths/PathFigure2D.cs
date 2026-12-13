using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Suite continue de segments partant de <paramref name="Start"/>.</summary>
public sealed record PathFigure2D(Point2D Start, IReadOnlyList<PathSegment2D> Segments, bool IsClosed = false)
{
    /// <summary>Tous les points de la figure, points de contrôle compris (enveloppe des courbes), dans l’ordre.</summary>
    public Point2D[] GetControlPolygon()
    {
        var count = 1;
        foreach (var segment in Segments)
            count += segment switch { CubicBezierSegment2D => 3, QuadraticBezierSegment2D => 2, _ => 1 };
        var points = new Point2D[count];
        var index = 0;
        points[index++] = Start;
        foreach (var segment in Segments)
        {
            switch (segment)
            {
                case CubicBezierSegment2D cubic:
                    points[index++] = cubic.Control1;
                    points[index++] = cubic.Control2;
                    break;
                case QuadraticBezierSegment2D quadratic:
                    points[index++] = quadratic.Control;
                    break;
            }
            points[index++] = segment.End;
        }
        return points;
    }
}
