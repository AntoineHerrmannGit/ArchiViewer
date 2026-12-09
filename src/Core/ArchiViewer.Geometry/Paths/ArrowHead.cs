using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Pointe de flèche triangulaire : la pointe puis les deux coins de la base.</summary>
public readonly record struct ArrowHead(Point2D Tip, Point2D BaseLeft, Point2D BaseRight)
{
    public const double Length = 11;
    public const double HalfWidth = 5;

    public IEnumerable<Point2D> Points => [Tip, BaseLeft, BaseRight];

    /// <summary>Flèche dont la pointe est en <paramref name="tip"/>, orientée depuis <paramref name="previous"/>.</summary>
    public static ArrowHead Create(Point2D tip, Point2D previous)
    {
        var dx = tip.X - previous.X;
        var dy = tip.Y - previous.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 0.001)
            return new ArrowHead(tip, tip, tip);

        var ux = dx / length;
        var uy = dy / length;
        var baseX = tip.X - ux * Length;
        var baseY = tip.Y - uy * Length;
        return new ArrowHead(
            tip,
            new Point2D(baseX - uy * HalfWidth, baseY + ux * HalfWidth),
            new Point2D(baseX + uy * HalfWidth, baseY - ux * HalfWidth));
    }
}
