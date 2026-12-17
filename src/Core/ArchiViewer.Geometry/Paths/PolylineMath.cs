using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Calculs sur les lignes brisées.</summary>
public static class PolylineMath
{
    /// <summary>Point situé à mi-longueur et tangente unitaire du segment qui le porte.</summary>
    public static (Point2D Position, Vector2D Tangent) GetMidpoint(IReadOnlyList<Point2D> points) =>
        GetPointAt(points, 0.5);

    /// <summary>
    /// Point situé à la fraction <paramref name="fraction"/> (0 au départ, 1 à l’arrivée) de la longueur de la ligne
    /// brisée, et tangente unitaire en ce point.
    /// </summary>
    public static (Point2D Position, Vector2D Tangent) GetPointAt(IReadOnlyList<Point2D> points, double fraction)
    {
        var totalLength = 0d;
        for (var index = 1; index < points.Count; index++)
            totalLength += (points[index] - points[index - 1]).Length;

        if (totalLength < 0.001)
            return (points[0], Vector2D.UnitX);

        var remainingLength = totalLength * Math.Clamp(fraction, 0, 1);
        for (var index = 1; index < points.Count; index++)
        {
            var segment = points[index] - points[index - 1];
            var segmentLength = segment.Length;
            if (segmentLength < 0.001)
                continue;

            if (remainingLength <= segmentLength)
            {
                segment /= segmentLength;
                return (points[index - 1] + segment * remainingLength, segment);
            }

            remainingLength -= segmentLength;
        }

        return (points[^1], (points[^1] - points[^2]).Normalized());
    }

    /// <summary>Rectangle englobant d’une ligne brisée (null si elle est vide).</summary>
    public static Rect2D? GetBounds(IReadOnlyList<Point2D> points)
    {
        if (points.Count == 0)
            return null;
        var (left, top, right, bottom) = (points[0].X, points[0].Y, points[0].X, points[0].Y);
        for (var index = 1; index < points.Count; index++)
        {
            var point = points[index];
            left = Math.Min(left, point.X);
            top = Math.Min(top, point.Y);
            right = Math.Max(right, point.X);
            bottom = Math.Max(bottom, point.Y);
        }
        return new Rect2D(left, top, right - left, bottom - top);
    }

    /// <summary>Longueur totale d’une ligne brisée.</summary>
    public static double GetLength(IReadOnlyList<Point2D> points)
    {
        var length = 0.0;
        for (var index = 1; index < points.Count; index++)
            length += (points[index] - points[index - 1]).Length;
        return length;
    }

    /// <summary>
    /// Copie de la ligne brisée dont le premier et le dernier point sont prolongés de <paramref name="extra"/> pixels
    /// dans le sens du segment qui les porte (la ligne elle-même si elle a moins de deux points).
    /// </summary>
    public static List<Point2D> ExtendEnds(List<Point2D> points, double extra)
    {
        if (points.Count < 2)
            return points;
        var extended = new List<Point2D>(points);
        extended[0] = Extend(points[1], points[0], extra);
        extended[^1] = Extend(points[^2], points[^1], extra);
        return extended;
    }

    private static Point2D Extend(Point2D from, Point2D end, double extra)
    {
        var direction = end - from;
        var length = direction.Length;
        return length < 1e-9 ? end : new Point2D(end.X + direction.X / length * extra, end.Y + direction.Y / length * extra);
    }
}
