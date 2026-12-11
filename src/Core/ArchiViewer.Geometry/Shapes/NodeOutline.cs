using System.Collections.Concurrent;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes;

/// <summary>
/// Contour réel d’une forme, tel qu’il est dessiné, élargi de l’écart laissé avant la pointe des liens :
/// rectangle et note aux coins arrondis, ellipse, losange aux coins arrondis, icône (logo et titre), texte (avec une
/// petite marge, puisqu’il n’a pas de contour visible).
/// </summary>
public static class NodeOutline
{
    /// <summary>Écart entre la pointe d’un lien et le contour de la forme.</summary>
    public const double ArrowGap = 3;

    /// <summary>Marge autour d’un texte libre, qui n’a pas de contour visible.</summary>
    public const double TextMargin = 4;

    private const int MaximumCachedDiamonds = 512;

    private static readonly ConcurrentDictionary<(double Width, double Height), Point2D[]> Diamonds = new();

    /// <summary>Vrai si le point est dans la forme ou à moins de <see cref="ArrowGap"/> de son contour.</summary>
    public static bool Contains(DiagramNode node, Point2D point)
    {
        ArgumentNullException.ThrowIfNull(node);
        var halfWidth = node.Width / 2;
        var halfHeight = node.Height / 2;
        var x = point.X - (node.X + halfWidth);
        var y = point.Y - (node.Y + halfHeight);

        switch (node.Shape)
        {
            case DiagramShapeKind.Ellipse:
            {
                var a = halfWidth + ArrowGap;
                var b = halfHeight + ArrowGap;
                return x * x / (a * a) + y * y / (b * b) <= 1;
            }
            case DiagramShapeKind.Diamond:
                return DiamondContains(node.Width, node.Height, new Point2D(x + halfWidth, y + halfHeight));
            case DiagramShapeKind.Text:
                return Math.Abs(x) <= halfWidth + TextMargin + ArrowGap && Math.Abs(y) <= halfHeight + TextMargin + ArrowGap;
            case DiagramShapeKind.Icon:
                return Math.Abs(x) <= halfWidth + ArrowGap && Math.Abs(y) <= halfHeight + ArrowGap;
            default:
                return RoundedRectangleContains(halfWidth, halfHeight, Math.Abs(x), Math.Abs(y));
        }
    }

    /// <summary>
    /// Sortie exacte d’une droite : paramètre s ∈ [0, 1] où le segment de <paramref name="inside"/> (dans le contour
    /// élargi) à <paramref name="outside"/> (hors du contour) le traverse. Null pour le losange, dont les arrondis se
    /// traitent par dichotomie.
    /// </summary>
    public static double? LineExit(DiagramNode node, Point2D inside, Point2D outside)
    {
        ArgumentNullException.ThrowIfNull(node);
        var halfWidth = node.Width / 2;
        var halfHeight = node.Height / 2;
        var px = inside.X - (node.X + halfWidth);
        var py = inside.Y - (node.Y + halfHeight);
        var dx = outside.X - inside.X;
        var dy = outside.Y - inside.Y;

        switch (node.Shape)
        {
            case DiagramShapeKind.Diamond:
                return null;
            case DiagramShapeKind.Ellipse:
            {
                var a = halfWidth + ArrowGap;
                var b = halfHeight + ArrowGap;
                return Clamp(LargerRoot(dx * dx / (a * a) + dy * dy / (b * b), 2 * (px * dx / (a * a) + py * dy / (b * b)),
                    px * px / (a * a) + py * py / (b * b) - 1));
            }
            case DiagramShapeKind.Text:
                return Clamp(BoxExit(px, py, dx, dy, halfWidth + TextMargin + ArrowGap, halfHeight + TextMargin + ArrowGap));
            case DiagramShapeKind.Icon:
                return Clamp(BoxExit(px, py, dx, dy, halfWidth + ArrowGap, halfHeight + ArrowGap));
            default:
            {
                var t = BoxExit(px, py, dx, dy, halfWidth + ArrowGap, halfHeight + ArrowGap);
                var radius = Math.Min(ShapeOutlines.RectangleCornerRadius, Math.Min(halfWidth, halfHeight));
                var (x, y) = (px + t * dx, py + t * dy);
                var (cornerX, cornerY) = (halfWidth - radius, halfHeight - radius);
                if (Math.Abs(x) <= cornerX || Math.Abs(y) <= cornerY)
                    return Clamp(t);

                // Sortie par un arrondi : cercle de rayon (arrondi + écart) centré dans le coin.
                var (cx, cy) = (Math.Sign(x) * cornerX, Math.Sign(y) * cornerY);
                var (qx, qy) = (px - cx, py - cy);
                var reach = radius + ArrowGap;
                return Clamp(LargerRoot(dx * dx + dy * dy, 2 * (qx * dx + qy * dy), qx * qx + qy * qy - reach * reach));
            }
        }
    }

    /// <summary>Sortie d’un rectangle centré de demi-côtés <paramref name="a"/> × <paramref name="b"/>.</summary>
    private static double BoxExit(double px, double py, double dx, double dy, double a, double b)
    {
        var tx = dx > 0 ? (a - px) / dx : dx < 0 ? (-a - px) / dx : double.PositiveInfinity;
        var ty = dy > 0 ? (b - py) / dy : dy < 0 ? (-b - py) / dy : double.PositiveInfinity;
        return Math.Min(tx, ty);
    }

    /// <summary>Plus grande racine de a·t² + b·t + c (la sortie, le point de départ étant à l’intérieur).</summary>
    private static double LargerRoot(double a, double b, double c)
    {
        if (a < 1e-12)
            return 0;
        var discriminant = Math.Max(0, b * b - 4 * a * c);
        return (-b + Math.Sqrt(discriminant)) / (2 * a);
    }

    private static double Clamp(double t) => double.IsFinite(t) ? Math.Clamp(t, 0, 1) : 0;

    /// <summary>Rectangle aux coins arrondis (rayon de l’affichage, borné par la demi-taille), élargi de l’écart.</summary>
    private static bool RoundedRectangleContains(double halfWidth, double halfHeight, double x, double y)
    {
        var radius = Math.Min(ShapeOutlines.RectangleCornerRadius, Math.Min(halfWidth, halfHeight));
        var a = halfWidth + ArrowGap;
        var b = halfHeight + ArrowGap;
        if (x > a || y > b)
            return false;

        // Dans un coin : distance au centre de l’arrondi.
        var cornerX = halfWidth - radius;
        var cornerY = halfHeight - radius;
        if (x <= cornerX || y <= cornerY)
            return true;
        var dx = x - cornerX;
        var dy = y - cornerY;
        var reach = radius + ArrowGap;
        return dx * dx + dy * dy <= reach * reach;
    }

    /// <summary>
    /// Losange dessiné (<see cref="ShapeOutlines.CreateDiamond"/>), en coordonnées locales, élargi de l’écart. Loin des
    /// sommets, le losange élargi est exactement un losange aux arêtes décalées : test direct. Près d’un sommet, où
    /// l’arrondi compte, test sur le contour échantillonné.
    /// </summary>
    private static bool DiamondContains(double width, double height, Point2D local)
    {
        var a = width / 2;
        var b = height / 2;
        var x = Math.Abs(local.X - a);
        var y = Math.Abs(local.Y - b);
        // Arêtes décalées de l’écart : x/a + y/b = 1 + écart · √(1/a² + 1/b²).
        var limit = 1 + ArrowGap * Math.Sqrt(1 / (a * a) + 1 / (b * b));
        var level = x / a + y / b;
        if (level > limit)
            return false;

        // Près d’un sommet (à moins du rayon d’arrondi plus l’écart) : l’arrondi rogne le losange.
        var reach = ShapeOutlines.MaximumDiamondCornerRadius * 2 + ArrowGap;
        var nearVertex = (x - a) * (x - a) + y * y <= reach * reach || x * x + (y - b) * (y - b) <= reach * reach;
        return !nearVertex || PolygonContains(width, height, local);
    }

    private static bool PolygonContains(double width, double height, Point2D local)
    {
        if (!Diamonds.TryGetValue((width, height), out var polygon))
            polygon = AddDiamond(width, height);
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
            if (DistanceToSegment(local, from, to) <= ArrowGap)
                return true;
        }
        return inside;
    }

    /// <summary>Contour échantillonné d’un losange de cette taille, gardé en cache (vidé au-delà de 512 tailles).</summary>
    private static Point2D[] AddDiamond(double width, double height)
    {
        var points = PathFlattening.Flatten(ShapeOutlines.CreateDiamond(width, height));
        if (points.Count > 1 && points[^1] == points[0])
            points.RemoveAt(points.Count - 1);
        var polygon = points.ToArray();
        if (Diamonds.Count >= MaximumCachedDiamonds)
            Diamonds.Clear();
        Diamonds[(width, height)] = polygon;
        return polygon;
    }

    private static double DistanceToSegment(Point2D point, Point2D from, Point2D to)
    {
        var edge = to - from;
        var lengthSquared = edge.LengthSquared;
        var t = lengthSquared < 1e-12 ? 0 : Math.Clamp(Vector2D.Dot(point - from, edge) / lengthSquared, 0, 1);
        return (point - (from + edge * t)).Length;
    }
}
