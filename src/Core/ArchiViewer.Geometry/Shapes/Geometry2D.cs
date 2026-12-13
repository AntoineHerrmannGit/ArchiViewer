using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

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
    /// Vrai si le segment [a, b] passe à moins de <paramref name="clearance"/> pixels de la forme (rectangle, ellipse
    /// ou losange inscrits dans <paramref name="bounds"/>), ou la traverse. La forme est agrandie de cette marge : un
    /// rectangle garde ses coins droits, une ellipse ses proportions, un losange ses angles (chaque côté est repoussé
    /// de la marge exactement). Les coins restent donc vifs : près d’un coin ou d’une pointe, l’écart exigé est un peu
    /// plus grand que la marge, jamais plus petit.
    /// </summary>
    public static bool SegmentNearShape(Point2D a, Point2D b, Rect2D bounds, DiagramShapeKind shape, double clearance)
    {
        var halfWidth = bounds.Width / 2;
        var halfHeight = bounds.Height / 2;
        if (halfWidth <= 0 || halfHeight <= 0)
            return false;

        double growX = clearance, growY = clearance;
        if (shape == DiagramShapeKind.Diamond)
        {
            // Côté x / a + y / b = 1 repoussé de la marge : a et b grandissent de marge × √(a² + b²) / b (ou / a).
            var hypotenuse = Math.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight);
            growX = clearance * hypotenuse / halfHeight;
            growY = clearance * hypotenuse / halfWidth;
        }
        var grown = new Rect2D(bounds.X - growX, bounds.Y - growY, bounds.Width + 2 * growX, bounds.Height + 2 * growY);
        return SegmentEntersShape(a, b, grown, shape, 0);
    }

    /// <summary>
    /// Vrai si le segment [a, b] entre à l’intérieur de la forme (rectangle, ellipse ou losange inscrits
    /// dans <paramref name="bounds"/>), réduite de <paramref name="inset"/> pixels pour ignorer un simple frôlement.
    /// Les formes Texte sont traitées comme des rectangles.
    /// </summary>
    public static bool SegmentEntersShape(Point2D a, Point2D b, Rect2D bounds, DiagramShapeKind shape, double inset)
    {
        var halfWidth = bounds.Width / 2 - inset;
        var halfHeight = bounds.Height / 2 - inset;
        if (halfWidth <= 0 || halfHeight <= 0)
            return false;

        // Repère normalisé : la forme devient le carré, le disque ou le losange « unité » centré à l’origine.
        var center = bounds.Center;
        var ax = (a.X - center.X) / halfWidth;
        var ay = (a.Y - center.Y) / halfHeight;
        var bx = (b.X - center.X) / halfWidth;
        var by = (b.Y - center.Y) / halfHeight;
        return shape switch
        {
            DiagramShapeKind.Ellipse => DistanceToOriginSquared(ax, ay, bx, by) < 1,
            DiagramShapeKind.Diamond => MinimumL1Norm(ax, ay, bx, by) < 1,
            _ => SegmentEntersUnitSquare(ax, ay, bx, by)
        };
    }

    /// <summary>Distance (au carré) de l’origine au segment.</summary>
    private static double DistanceToOriginSquared(double ax, double ay, double bx, double by)
    {
        var dx = bx - ax;
        var dy = by - ay;
        var lengthSquared = dx * dx + dy * dy;
        var t = lengthSquared < 1e-12 ? 0 : Math.Clamp(-(ax * dx + ay * dy) / lengthSquared, 0, 1);
        var x = ax + t * dx;
        var y = ay + t * dy;
        return x * x + y * y;
    }

    /// <summary>
    /// Minimum de |x| + |y| le long du segment. Cette fonction est convexe et linéaire par morceaux :
    /// son minimum est atteint à une extrémité ou là où le segment coupe un axe.
    /// </summary>
    private static double MinimumL1Norm(double ax, double ay, double bx, double by)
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
        return minimum;
    }

    /// <summary>Découpage de Liang–Barsky : le segment traverse-t-il l’intérieur du carré [-1, 1]² ?</summary>
    private static bool SegmentEntersUnitSquare(double ax, double ay, double bx, double by)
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

    /// <summary>Vrai si le point est dans le rectangle agrandi de <paramref name="margin"/>.</summary>
    public static bool Contains(Rect2D bounds, Point2D point, double margin) =>
        point.X >= bounds.Left - margin && point.X <= bounds.Right + margin &&
        point.Y >= bounds.Top - margin && point.Y <= bounds.Bottom + margin;
}
