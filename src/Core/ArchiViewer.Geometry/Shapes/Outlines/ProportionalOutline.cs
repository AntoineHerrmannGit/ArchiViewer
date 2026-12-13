using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>
/// Contour dessiné par un tracé qui suit la taille de la forme (aucune longueur fixe en pixels) : triangle, hexagone,
/// cylindre, nuage… La classe dérivée ne fournit que son tracé, dans un repère quelconque ; il est ramené au
/// rectangle de la forme, qu’il touche sur ses quatre côtés. Tout le reste en découle, à partir du tracé aplati en
/// polygone (12 points par courbe) : appartenance, défauts des liens, marge.
/// </summary>
public abstract class ProportionalOutline : ShapeOutline
{
    private readonly Lazy<UnitShape> _unit;

    protected ProportionalOutline() => _unit = new Lazy<UnitShape>(CreateUnitShape);

    public sealed override OutlineDrawing Drawing => OutlineDrawing.Path;

    /// <summary>Contour fermé, dans un repère quelconque (seules ses proportions comptent).</summary>
    protected abstract PathFigure2D CreateRawFigure();

    /// <summary>Traits intérieurs, dans le même repère que <see cref="CreateRawFigure"/>.</summary>
    protected virtual IReadOnlyList<PathFigure2D> CreateRawDetails() => [];

    public sealed override PathFigure2D CreateFigure(double width, double height) =>
        Scale(_unit.Value.Figure, width, height);

    public sealed override IReadOnlyList<PathFigure2D> CreateDetails(double width, double height) =>
        _unit.Value.Details.Select(detail => Scale(detail, width, height)).ToArray();

    /// <summary>Dans le polygone, ou à moins de <see cref="NodeOutline.ArrowGap"/> de son bord.</summary>
    public sealed override bool Contains(double halfWidth, double halfHeight, double x, double y)
    {
        var polygon = _unit.Value.Polygon;
        var inside = false;
        var nearest = double.PositiveInfinity;
        for (int index = 0, previous = polygon.Length - 1; index < polygon.Length; previous = index++)
        {
            var from = new Point2D(polygon[previous].X * halfWidth, polygon[previous].Y * halfHeight);
            var to = new Point2D(polygon[index].X * halfWidth, polygon[index].Y * halfHeight);
            if ((to.Y > y) != (from.Y > y) && x < (from.X - to.X) * (y - to.Y) / (from.Y - to.Y) + to.X)
                inside = !inside;
            nearest = Math.Min(nearest, OutlineMath.DistanceToSegment(new Point2D(x, y), from, to));
        }
        return inside || nearest <= NodeOutline.ArrowGap;
    }

    /// <summary>Pas de calcul exact : la coupe des liens cherche la sortie par dichotomie.</summary>
    public sealed override double? LineExit(double halfWidth, double halfHeight, double px, double py, double dx, double dy) => null;

    /// <summary>
    /// Le segment est coupé par les arêtes du polygone (sommets compris) en morceaux : il entre dans la forme si le
    /// milieu d’un morceau est strictement dedans. Une droite qui passe par deux sommets est ainsi bien vue.
    /// </summary>
    public sealed override bool SegmentEntersUnit(double ax, double ay, double bx, double by)
    {
        var polygon = _unit.Value.Polygon;
        var (dx, dy) = (bx - ax, by - ay);
        Span<double> cuts = stackalloc double[polygon.Length + 2];
        var count = 0;
        cuts[count++] = 0;
        cuts[count++] = 1;
        for (int index = 0, previous = polygon.Length - 1; index < polygon.Length; previous = index++)
        {
            var (px, py) = (polygon[previous].X, polygon[previous].Y);
            var (ex, ey) = (polygon[index].X - px, polygon[index].Y - py);
            var denominator = dx * ey - dy * ex;
            if (Math.Abs(denominator) < 1e-12)
                continue;
            var t = ((px - ax) * ey - (py - ay) * ex) / denominator;
            var u = ((px - ax) * dy - (py - ay) * dx) / denominator;
            if (t is > 0 and < 1 && u is >= 0 and <= 1)
                cuts[count++] = t;
        }
        cuts[..count].Sort();
        for (var index = 1; index < count; index++)
        {
            var middle = (cuts[index - 1] + cuts[index]) / 2;
            if (cuts[index] - cuts[index - 1] > 1e-9 && UnitContains(polygon, new Point2D(ax + middle * dx, ay + middle * dy)))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Forme agrandie autour de son centre, assez pour que le bord le plus proche du centre recule de la marge :
    /// partout ailleurs, il recule au moins d’autant.
    /// </summary>
    public sealed override (double X, double Y) Growth(double halfWidth, double halfHeight, double clearance)
    {
        var polygon = _unit.Value.Polygon;
        var nearest = double.PositiveInfinity;
        for (int index = 0, previous = polygon.Length - 1; index < polygon.Length; previous = index++)
        {
            var from = new Point2D(polygon[previous].X * halfWidth, polygon[previous].Y * halfHeight);
            var to = new Point2D(polygon[index].X * halfWidth, polygon[index].Y * halfHeight);
            nearest = Math.Min(nearest, OutlineMath.DistanceToSegment(new Point2D(0, 0), from, to));
        }
        var factor = clearance / Math.Max(nearest, 1e-6);
        return (halfWidth * factor, halfHeight * factor);
    }

    public sealed override double NearReach(Rect2D bounds, double clearance)
    {
        var (x, y) = Growth(bounds.Width / 2, bounds.Height / 2, clearance);
        return Math.Max(x, y) + clearance;
    }

    private static bool UnitContains(Point2D[] polygon, Point2D point)
    {
        var inside = false;
        for (int index = 0, previous = polygon.Length - 1; index < polygon.Length; previous = index++)
        {
            var from = polygon[previous];
            var to = polygon[index];
            if ((to.Y > point.Y) != (from.Y > point.Y) && point.X < (from.X - to.X) * (point.Y - to.Y) / (from.Y - to.Y) + to.X)
                inside = !inside;
        }
        return inside;
    }

    private UnitShape CreateUnitShape()
    {
        var raw = CreateRawFigure();
        var points = PathFlattening.Flatten(raw);
        var (minX, maxX) = (points.Min(point => point.X), points.Max(point => point.X));
        var (minY, maxY) = (points.Min(point => point.Y), points.Max(point => point.Y));
        Point2D ToUnit(Point2D point) => new((point.X - minX) / (maxX - minX), (point.Y - minY) / (maxY - minY));

        var figure = Map(raw, ToUnit);
        var details = CreateRawDetails().Select(detail => Map(detail, ToUnit)).ToArray();
        var flat = PathFlattening.Flatten(figure);
        if (flat.Count > 1 && flat[^1] == flat[0])
            flat.RemoveAt(flat.Count - 1);
        // Polygone dans le repère [-1, 1]², centré sur la forme.
        var polygon = flat.Select(point => new Point2D(point.X * 2 - 1, point.Y * 2 - 1)).ToArray();
        return new UnitShape(figure, details, polygon);
    }

    private static PathFigure2D Scale(PathFigure2D figure, double width, double height) =>
        Map(figure, point => new Point2D(point.X * width, point.Y * height));

    private static PathFigure2D Map(PathFigure2D figure, Func<Point2D, Point2D> map) =>
        new(map(figure.Start), figure.Segments.Select(segment => segment switch
        {
            CubicBezierSegment2D cubic => (PathSegment2D)new CubicBezierSegment2D(map(cubic.Control1), map(cubic.Control2), map(cubic.End)),
            QuadraticBezierSegment2D quadratic => new QuadraticBezierSegment2D(map(quadratic.Control), map(quadratic.End)),
            _ => new LineSegment2D(map(segment.End))
        }).ToArray(), figure.IsClosed);

    /// <summary>Polygone fermé passant par les sommets donnés.</summary>
    protected static PathFigure2D Polygon(params Point2D[] vertices) =>
        new(vertices[0], vertices.Skip(1).Select(vertex => (PathSegment2D)new LineSegment2D(vertex)).ToArray(), IsClosed: true);
}
