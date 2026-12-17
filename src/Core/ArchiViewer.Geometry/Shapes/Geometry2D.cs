using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes.Outlines;

namespace ArchiViewer.Geometry.Shapes;

/// <summary>Calculs géométriques des moteurs de mise en page : écarts entre formes, intersections de segments, segment et forme.</summary>
public static class Geometry2D
{
    /// <summary>
    /// Écart entre les bords de deux rectangles : distance euclidienne s’ils sont séparés,
    /// valeur négative (moins la plus petite pénétration) s’ils se chevauchent.
    /// </summary>
    public static double Gap(Rect2D first, Rect2D second)
    {
        var overlapX = Math.Min(first.Right, second.Right) - Math.Max(first.Left, second.Left);
        var overlapY = Math.Min(first.Bottom, second.Bottom) - Math.Max(first.Top, second.Top);
        if (overlapX > 0 && overlapY > 0)
            return -Math.Min(overlapX, overlapY);
        var gapX = Math.Max(0, -overlapX);
        var gapY = Math.Max(0, -overlapY);
        return Math.Sqrt(gapX * gapX + gapY * gapY);
    }

    /// <summary>Vrai si les segments [a, b] et [c, d] se coupent en un point intérieur aux deux (pas aux extrémités, pas colinéaires).</summary>
    public static bool SegmentsCross(Point2D a, Point2D b, Point2D c, Point2D d, out Point2D crossing)
    {
        crossing = default;
        var rX = b.X - a.X;
        var rY = b.Y - a.Y;
        var sX = d.X - c.X;
        var sY = d.Y - c.Y;
        var denominator = rX * sY - rY * sX;
        if (Math.Abs(denominator) < 1e-9)
            return false;

        var qpX = c.X - a.X;
        var qpY = c.Y - a.Y;
        var t = (qpX * sY - qpY * sX) / denominator;
        var u = (qpX * rY - qpY * rX) / denominator;
        const double epsilon = 1e-6;
        if (t <= epsilon || t >= 1 - epsilon || u <= epsilon || u >= 1 - epsilon)
            return false;

        crossing = new Point2D(a.X + t * rX, a.Y + t * rY);
        return true;
    }

    /// <summary>
    /// Longueur sur laquelle les segments [a, b] et [c, d] se superposent : parallèles (à 1° près), à moins de
    /// <paramref name="distance"/> pixels l’un de l’autre, sur une partie commune ; 0 sinon.
    /// <paramref name="middle"/> est le milieu de la partie commune, sur [a, b].
    /// </summary>
    public static double SegmentsOverlap(Point2D a, Point2D b, Point2D c, Point2D d, double distance, out Point2D middle)
    {
        middle = default;
        var rX = b.X - a.X;
        var rY = b.Y - a.Y;
        var length = Math.Sqrt(rX * rX + rY * rY);
        var sX = d.X - c.X;
        var sY = d.Y - c.Y;
        var other = Math.Sqrt(sX * sX + sY * sY);
        if (length < 1e-9 || other < 1e-9 || Math.Abs(rX * sY - rY * sX) > 0.0175 * length * other)
            return 0;
        var (uX, uY) = (rX / length, rY / length);
        // Distances de c et d à la droite (a, b), puis positions de c et d le long de [a, b].
        if (Math.Abs((c.X - a.X) * uY - (c.Y - a.Y) * uX) > distance || Math.Abs((d.X - a.X) * uY - (d.Y - a.Y) * uX) > distance)
            return 0;
        var first = (c.X - a.X) * uX + (c.Y - a.Y) * uY;
        var second = (d.X - a.X) * uX + (d.Y - a.Y) * uY;
        var start = Math.Max(0, Math.Min(first, second));
        var end = Math.Min(length, Math.Max(first, second));
        if (end <= start)
            return 0;
        var center = (start + end) / 2;
        middle = new Point2D(a.X + uX * center, a.Y + uY * center);
        return end - start;
    }

    /// <summary>
    /// Vrai si le segment [a, b] passe à moins de <paramref name="clearance"/> pixels de la forme inscrite dans
    /// <paramref name="bounds"/>, ou la traverse. La forme est agrandie de cette marge (<see cref="ShapeOutline.Growth"/>) :
    /// un rectangle garde ses coins droits, une ellipse ses proportions, un losange ses angles (chaque côté est
    /// repoussé de la marge exactement). Les coins restent donc vifs : près d’un coin ou d’une pointe, l’écart exigé
    /// est un peu plus grand que la marge, jamais plus petit.
    /// </summary>
    public static bool SegmentNearShape(Point2D a, Point2D b, Rect2D bounds, DiagramShapeKind shape, double clearance)
    {
        var halfWidth = bounds.Width / 2;
        var halfHeight = bounds.Height / 2;
        if (halfWidth <= 0 || halfHeight <= 0)
            return false;

        var (growX, growY) = ShapeOutlines.For(shape).Growth(halfWidth, halfHeight, clearance);
        var grown = new Rect2D(bounds.X - growX, bounds.Y - growY, bounds.Width + 2 * growX, bounds.Height + 2 * growY);
        return SegmentEntersShape(a, b, grown, shape, 0);
    }

    /// <summary>
    /// Vrai si le segment [a, b] entre à l’intérieur de la forme inscrite dans <paramref name="bounds"/>, réduite de
    /// <paramref name="inset"/> pixels pour ignorer un simple frôlement (<see cref="ShapeOutline.SegmentEntersUnit"/>).
    /// Les formes Texte, Note et Icône sont traitées comme des rectangles.
    /// </summary>
    public static bool SegmentEntersShape(Point2D a, Point2D b, Rect2D bounds, DiagramShapeKind shape, double inset)
    {
        var halfWidth = bounds.Width / 2 - inset;
        var halfHeight = bounds.Height / 2 - inset;
        if (halfWidth <= 0 || halfHeight <= 0)
            return false;

        // Repère normalisé : la forme remplit le carré [-1, 1]² centré à l’origine.
        var center = bounds.Center;
        var ax = (a.X - center.X) / halfWidth;
        var ay = (a.Y - center.Y) / halfHeight;
        var bx = (b.X - center.X) / halfWidth;
        var by = (b.Y - center.Y) / halfHeight;
        return ShapeOutlines.For(shape).SegmentEntersUnit(ax, ay, bx, by);
    }

    /// <summary>Vrai si le point est dans le rectangle agrandi de <paramref name="margin"/>.</summary>
    public static bool Contains(Rect2D bounds, Point2D point, double margin) =>
        point.X >= bounds.Left - margin && point.X <= bounds.Right + margin &&
        point.Y >= bounds.Top - margin && point.Y <= bounds.Bottom + margin;
}
