using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes;

/// <summary>Contours des formes, en coordonnées locales (0,0 en haut à gauche).</summary>
public static class ShapeOutlines
{
    /// <summary>Rayon des coins des rectangles.</summary>
    public const double RectangleCornerRadius = 14;

    /// <summary>Distance maximale, le long des arêtes, entre un sommet du losange et le début de son arrondi.</summary>
    public const double MaximumDiamondCornerRadius = 12;

    /// <summary>Losange aux coins arrondis (rayon au plus 12, ou 22 % du côté).</summary>
    public static PathFigure2D CreateDiamond(double width, double height)
    {
        var vertices = new[]
        {
            new Point2D(width / 2, 0),
            new Point2D(width, height / 2),
            new Point2D(width / 2, height),
            new Point2D(0, height / 2)
        };
        var edgeLength = (vertices[1] - vertices[0]).Length;
        var cornerRadius = Math.Min(MaximumDiamondCornerRadius, edgeLength * 0.22);
        var corners = new (Point2D Before, Point2D After)[vertices.Length];

        for (var index = 0; index < vertices.Length; index++)
        {
            var vertex = vertices[index];
            var toPrevious = (vertices[(index + vertices.Length - 1) % vertices.Length] - vertex).Normalized();
            var toNext = (vertices[(index + 1) % vertices.Length] - vertex).Normalized();
            corners[index] = (vertex + toPrevious * cornerRadius, vertex + toNext * cornerRadius);
        }

        var segments = new List<PathSegment2D>();
        for (var index = 1; index < vertices.Length; index++)
        {
            segments.Add(new LineSegment2D(corners[index].Before));
            segments.Add(new QuadraticBezierSegment2D(vertices[index], corners[index].After));
        }
        segments.Add(new LineSegment2D(corners[0].Before));
        segments.Add(new QuadraticBezierSegment2D(vertices[0], corners[0].After));
        return new PathFigure2D(corners[0].After, segments, IsClosed: true);
    }
}
