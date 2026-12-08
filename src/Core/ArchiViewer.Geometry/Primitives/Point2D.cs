namespace ArchiViewer.Geometry.Primitives;

/// <summary>Point 2D en coordonnées du canevas.</summary>
public readonly record struct Point2D(double X, double Y)
{
    public static Point2D operator +(Point2D point, Vector2D vector) => new(point.X + vector.X, point.Y + vector.Y);

    public static Point2D operator -(Point2D point, Vector2D vector) => new(point.X - vector.X, point.Y - vector.Y);

    public static Vector2D operator -(Point2D first, Point2D second) => new(first.X - second.X, first.Y - second.Y);
}
