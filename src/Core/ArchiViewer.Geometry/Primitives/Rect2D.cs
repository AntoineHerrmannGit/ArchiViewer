namespace ArchiViewer.Geometry.Primitives;

/// <summary>Rectangle aligné sur les axes (mêmes règles d’intersection que System.Windows.Rect).</summary>
public readonly record struct Rect2D(double X, double Y, double Width, double Height)
{
    public double Left => X;
    public double Top => Y;
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public Point2D Center => new(X + Width / 2, Y + Height / 2);

    /// <summary>Rectangle défini par deux coins opposés quelconques.</summary>
    public static Rect2D FromCorners(Point2D first, Point2D second) => new(
        Math.Min(first.X, second.X),
        Math.Min(first.Y, second.Y),
        Math.Abs(second.X - first.X),
        Math.Abs(second.Y - first.Y));

    /// <summary>Vrai si les rectangles se touchent ou se chevauchent (bords inclus).</summary>
    public bool IntersectsWith(Rect2D other) =>
        other.Left <= Right && other.Right >= Left && other.Top <= Bottom && other.Bottom >= Top;

    public Rect2D Union(Rect2D other)
    {
        var left = Math.Min(Left, other.Left);
        var top = Math.Min(Top, other.Top);
        return new Rect2D(left, top, Math.Max(Right, other.Right) - left, Math.Max(Bottom, other.Bottom) - top);
    }

    /// <summary>Rectangle agrandi de <paramref name="margin"/> de chaque côté.</summary>
    public Rect2D Inflate(double margin) => new(X - margin, Y - margin, Width + 2 * margin, Height + 2 * margin);

    public Rect2D Union(Point2D point) => Union(new Rect2D(point.X, point.Y, 0, 0));
}
