using System.Collections.Concurrent;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Losange aux coins arrondis, dont les sommets sont au milieu des côtés du rectangle de la forme.</summary>
public sealed class DiamondOutline : ShapeOutline
{
    private const int MaximumCachedPolygons = 512;

    private readonly ConcurrentDictionary<(double Width, double Height), Point2D[]> _polygons = new();

    public override OutlineDrawing Drawing => OutlineDrawing.Path;

    /// <summary>Losange aux coins arrondis (rayon au plus 12, ou 22 % du côté).</summary>
    public override PathFigure2D CreateFigure(double width, double height)
    {
        var vertices = new[]
        {
            new Point2D(width / 2, 0),
            new Point2D(width, height / 2),
            new Point2D(width / 2, height),
            new Point2D(0, height / 2)
        };
        var edgeLength = (vertices[1] - vertices[0]).Length;
        var cornerRadius = Math.Min(ShapeOutlines.MaximumDiamondCornerRadius, edgeLength * 0.22);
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

    /// <summary>
    /// Loin des sommets, le losange élargi est exactement un losange aux arêtes décalées : test direct. Près d’un
    /// sommet, où l’arrondi compte, test sur le contour échantillonné.
    /// </summary>
    public override bool Contains(double halfWidth, double halfHeight, double x, double y)
    {
        var gap = NodeOutline.ArrowGap;
        var width = halfWidth * 2;
        var height = halfHeight * 2;
        var local = new Point2D(x + halfWidth, y + halfHeight);
        var a = width / 2;
        var b = height / 2;
        var ux = Math.Abs(local.X - a);
        var uy = Math.Abs(local.Y - b);
        // Arêtes décalées de l’écart : x/a + y/b = 1 + écart · √(1/a² + 1/b²).
        var limit = 1 + gap * Math.Sqrt(1 / (a * a) + 1 / (b * b));
        var level = ux / a + uy / b;
        if (level > limit)
            return false;

        // Près d’un sommet (à moins du rayon d’arrondi plus l’écart) : l’arrondi rogne le losange.
        var reach = ShapeOutlines.MaximumDiamondCornerRadius * 2 + gap;
        var nearVertex = (ux - a) * (ux - a) + uy * uy <= reach * reach || ux * ux + (uy - b) * (uy - b) <= reach * reach;
        return !nearVertex || PolygonContains(width, height, local);
    }

    /// <summary>Pas de calcul exact à cause des arrondis : l’appelant cherche par dichotomie.</summary>
    public override double? LineExit(double halfWidth, double halfHeight, double px, double py, double dx, double dy) => null;

    /// <summary>
    /// Le losange unité |x| + |y| &lt; 1. Le minimum de |x| + |y| le long du segment, fonction convexe et linéaire par
    /// morceaux, est atteint à une extrémité ou là où le segment coupe un axe.
    /// </summary>
    public override bool SegmentEntersUnit(double ax, double ay, double bx, double by)
    {
        var minimum = Math.Min(Math.Abs(ax) + Math.Abs(ay), Math.Abs(bx) + Math.Abs(by));
        if (Math.Abs(bx - ax) > 1e-12)
        {
            var t = -ax / (bx - ax);
            if (t is > 0 and < 1)
                minimum = Math.Min(minimum, Math.Abs(ay + t * (by - ay)));
        }
        if (Math.Abs(by - ay) > 1e-12)
        {
            var t = -ay / (by - ay);
            if (t is > 0 and < 1)
                minimum = Math.Min(minimum, Math.Abs(ax + t * (bx - ax)));
        }
        return minimum < 1;
    }

    /// <summary>Côté x / a + y / b = 1 repoussé de la marge : a et b grandissent de marge × √(a² + b²) / b (ou / a).</summary>
    public override (double X, double Y) Growth(double halfWidth, double halfHeight, double clearance)
    {
        var hypotenuse = Math.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight);
        return (clearance * hypotenuse / halfHeight, clearance * hypotenuse / halfWidth);
    }

    /// <summary>Les pointes s’éloignent beaucoup du rectangle quand la marge grandit : large recherche.</summary>
    public override double NearReach(Rect2D bounds, double clearance) =>
        3 * clearance + Math.Max(bounds.Width, bounds.Height);

    private bool PolygonContains(double width, double height, Point2D local)
    {
        if (!_polygons.TryGetValue((width, height), out var polygon))
            polygon = AddPolygon(width, height);
        // Polygone convexe : à l’intérieur si le point est du bon côté de toutes les arêtes ; sinon, l’arête la plus
        // proche est parmi celles dont il est du mauvais côté.
        var inside = true;
        for (var index = 0; index < polygon.Length; index++)
        {
            var from = polygon[index];
            var to = polygon[(index + 1) % polygon.Length];
            if ((to.X - from.X) * (local.Y - from.Y) - (to.Y - from.Y) * (local.X - from.X) >= 0)
                continue;
            inside = false;
            if (OutlineMath.DistanceToSegment(local, from, to) <= NodeOutline.ArrowGap)
                return true;
        }
        return inside;
    }

    /// <summary>Contour échantillonné d’un losange de cette taille, gardé en cache (vidé au-delà de 512 tailles).</summary>
    private Point2D[] AddPolygon(double width, double height)
    {
        var points = PathFlattening.Flatten(CreateFigure(width, height));
        if (points.Count > 1 && points[^1] == points[0])
            points.RemoveAt(points.Count - 1);
        var polygon = points.ToArray();
        if (_polygons.Count >= MaximumCachedPolygons)
            _polygons.Clear();
        _polygons[(width, height)] = polygon;
        return polygon;
    }
}
