using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Calculs partagés par les contours.</summary>
internal static class OutlineMath
{
    /// <summary>Sortie d’un rectangle centré de demi-côtés <paramref name="a"/> × <paramref name="b"/>.</summary>
    public static double BoxExit(double px, double py, double dx, double dy, double a, double b)
    {
        var tx = dx > 0 ? (a - px) / dx : dx < 0 ? (-a - px) / dx : double.PositiveInfinity;
        var ty = dy > 0 ? (b - py) / dy : dy < 0 ? (-b - py) / dy : double.PositiveInfinity;
        return Math.Min(tx, ty);
    }

    /// <summary>Plus grande racine de a·t² + b·t + c (la sortie, le point de départ étant à l’intérieur).</summary>
    public static double LargerRoot(double a, double b, double c)
    {
        if (a < 1e-12)
            return 0;
        var discriminant = Math.Max(0, b * b - 4 * a * c);
        return (-b + Math.Sqrt(discriminant)) / (2 * a);
    }

    /// <summary>Découpage de Liang–Barsky : le segment traverse-t-il l’intérieur du carré [-1, 1]² ?</summary>
    public static bool SegmentEntersUnitSquare(double ax, double ay, double bx, double by)
    {
        var enter = 0.0;
        var leave = 1.0;
        var dx = bx - ax;
        var dy = by - ay;
        return Clip(-dx, ax + 1, ref enter, ref leave) &&
               Clip(dx, 1 - ax, ref enter, ref leave) &&
               Clip(-dy, ay + 1, ref enter, ref leave) &&
               Clip(dy, 1 - ay, ref enter, ref leave) &&
               leave - enter > 1e-9;
    }

    public static double DistanceToSegment(Point2D point, Point2D from, Point2D to)
    {
        var edge = to - from;
        var lengthSquared = edge.LengthSquared;
        var t = lengthSquared < 1e-12 ? 0 : Math.Clamp(Vector2D.Dot(point - from, edge) / lengthSquared, 0, 1);
        return (point - (from + edge * t)).Length;
    }

    private static bool Clip(double direction, double distance, ref double enter, ref double leave)
    {
        if (Math.Abs(direction) < 1e-12)
            return distance > 0;
        var t = distance / direction;
        if (direction < 0)
        {
            if (t > leave)
                return false;
            enter = Math.Max(enter, t);
        }
        else
        {
            if (t < enter)
                return false;
            leave = Math.Min(leave, t);
        }
        return true;
    }
}
