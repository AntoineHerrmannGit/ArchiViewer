using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Défauts des tracés de liens, mesurés de la même façon par le dessin et par les optimiseurs : deux liens se croisent
/// hors des formes qu’ils partagent ; deux liens se superposent (l’un court sur l’autre) ; un lien passe sous une forme (contour réduit de <see cref="ShapeInset"/>) ; un
/// lien passe trop près d’une forme. Les tracés sont des lignes brisées accompagnées de leur rectangle englobant, qui
/// sert de tri rapide ; aucune méthode n’alloue de mémoire.
/// </summary>
public static class LinkFaults
{
    /// <summary>Réduction du contour d’une forme (pixels) : un lien qui la frôle ne passe pas dessous.</summary>
    public const double ShapeInset = 2;

    /// <summary>Rayon (pixels) autour d’une forme commune à deux liens où leurs croisements ne comptent pas.</summary>
    public const double SharedEndTolerance = 8;

    /// <summary>
    /// Vrai si les deux lignes brisées se croisent ailleurs qu’autour des formes communes <paramref name="sharedEnds"/>
    /// (deux au plus).
    /// </summary>
    public static bool Cross(
        IReadOnlyList<Point2D> first, Rect2D firstBox, IReadOnlyList<Point2D> second, Rect2D secondBox,
        ReadOnlySpan<Rect2D> sharedEnds)
    {
        if (!firstBox.IntersectsWith(secondBox))
            return false;
        for (var i = 1; i < first.Count; i++)
        {
            var (a, b) = (first[i - 1], first[i]);
            // Tri rapide : un segment hors du rectangle de l’autre ligne ne peut pas la croiser.
            if (Math.Max(a.X, b.X) < secondBox.Left || Math.Min(a.X, b.X) > secondBox.Right ||
                Math.Max(a.Y, b.Y) < secondBox.Top || Math.Min(a.Y, b.Y) > secondBox.Bottom)
                continue;
            for (var j = 1; j < second.Count; j++)
            {
                if (Geometry2D.SegmentsCross(a, b, second[j - 1], second[j], out var crossing) && !NearAny(sharedEnds, crossing))
                    return true;
            }
        }
        return false;
    }

    /// <summary>Écart (pixels) en deçà duquel deux segments parallèles se confondent à l’œil.</summary>
    public const double OverlapDistance = 12;

    /// <summary>Longueur commune (pixels) au-delà de laquelle deux liens confondus se superposent.</summary>
    public const double OverlapLength = 8;

    /// <summary>
    /// Vrai si les deux lignes brisées se superposent : un segment de l’une court sur un segment de l’autre (à moins de
    /// <see cref="OverlapDistance"/>) sur plus de <see cref="OverlapLength"/>, ailleurs qu’autour des formes communes
    /// <paramref name="sharedEnds"/>. Ce défaut échappe aux croisements : deux segments confondus ne se coupent pas.
    /// </summary>
    public static bool Overlap(
        IReadOnlyList<Point2D> first, Rect2D firstBox, IReadOnlyList<Point2D> second, Rect2D secondBox,
        ReadOnlySpan<Rect2D> sharedEnds)
    {
        if (!firstBox.Inflate(OverlapDistance).IntersectsWith(secondBox))
            return false;
        for (var i = 1; i < first.Count; i++)
        {
            var (a, b) = (first[i - 1], first[i]);
            if (Math.Max(a.X, b.X) < secondBox.Left - OverlapDistance || Math.Min(a.X, b.X) > secondBox.Right + OverlapDistance ||
                Math.Max(a.Y, b.Y) < secondBox.Top - OverlapDistance || Math.Min(a.Y, b.Y) > secondBox.Bottom + OverlapDistance)
                continue;
            for (var j = 1; j < second.Count; j++)
            {
                if (Geometry2D.SegmentsOverlap(a, b, second[j - 1], second[j], OverlapDistance, out var middle) > OverlapLength &&
                    !NearAny(sharedEnds, middle))
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Indice (dans la ligne) de la fin du premier segment qui entre dans la forme, ou −1 si aucun n’y entre.
    /// </summary>
    public static int FirstSegmentInside(IReadOnlyList<Point2D> line, Rect2D lineBox, Rect2D bounds, DiagramShapeKind shape)
    {
        if (!lineBox.IntersectsWith(bounds))
            return -1;
        for (var index = 1; index < line.Count; index++)
        {
            if (Geometry2D.SegmentEntersShape(line[index - 1], line[index], bounds, shape, ShapeInset))
                return index;
        }
        return -1;
    }

    /// <summary>
    /// Indice de la fin du premier segment à moins de <paramref name="clearance"/> du contour de la forme, ou −1.
    /// <paramref name="reach"/> agrandit le rectangle de la forme pour le tri rapide (un losange s’agrandit de plus
    /// que la marge, ses côtés étant obliques).
    /// </summary>
    public static int FirstSegmentNear(
        IReadOnlyList<Point2D> line, Rect2D lineBox, Rect2D bounds, DiagramShapeKind shape, double clearance, double reach)
    {
        if (!lineBox.Inflate(reach).IntersectsWith(bounds))
            return -1;
        for (var index = 1; index < line.Count; index++)
        {
            if (Geometry2D.SegmentNearShape(line[index - 1], line[index], bounds, shape, clearance))
                return index;
        }
        return -1;
    }

    /// <summary>Agrandissement du rectangle d’une forme suffisant pour trouver les liens à moins de la marge.</summary>
    public static double NearReach(Rect2D bounds, DiagramShapeKind shape, double clearance) =>
        ShapeOutlines.For(shape).NearReach(bounds, clearance);

    private static bool NearAny(ReadOnlySpan<Rect2D> sharedEnds, Point2D point)
    {
        foreach (var rect in sharedEnds)
        {
            if (Geometry2D.Contains(rect, point, SharedEndTolerance))
                return true;
        }
        return false;
    }
}
