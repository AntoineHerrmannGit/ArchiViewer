using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Approximation d’un tracé par une ligne brisée (les courbes sont échantillonnées).</summary>
public static class PathFlattening
{
    /// <summary>Nombre de segments par courbe de Bézier.</summary>
    public const int CurveSamples = 12;

    public static List<Point2D> Flatten(PathFigure2D figure)
    {
        ArgumentNullException.ThrowIfNull(figure);
        var count = 1;
        foreach (var segment in figure.Segments)
            count += segment is LineSegment2D ? 1 : CurveSamples;
        var points = new List<Point2D>(count) { figure.Start };
        var current = figure.Start;
        foreach (var segment in figure.Segments)
        {
            switch (segment)
            {
                case CubicBezierSegment2D cubic:
                    for (var sample = 1; sample <= CurveSamples; sample++)
                    {
                        var (position, _) = BezierMath.GetCubicPointAndTangent(
                            current, cubic.Control1, cubic.Control2, cubic.End, (double)sample / CurveSamples);
                        points.Add(position);
                    }
                    break;
                case QuadraticBezierSegment2D quadratic:
                    for (var sample = 1; sample <= CurveSamples; sample++)
                    {
                        var t = (double)sample / CurveSamples;
                        var inverse = 1 - t;
                        points.Add(new Point2D(
                            inverse * inverse * current.X + 2 * inverse * t * quadratic.Control.X + t * t * quadratic.End.X,
                            inverse * inverse * current.Y + 2 * inverse * t * quadratic.Control.Y + t * t * quadratic.End.Y));
                    }
                    break;
                default:
                    points.Add(segment.End);
                    break;
            }
            current = segment.End;
        }
        return points;
    }
}
