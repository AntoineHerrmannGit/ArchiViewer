using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Editing.Routes;

/// <summary>
/// Points de passage réglés d’un lien pendant le déplacement de ses formes, calculés depuis ceux du début du geste.
/// Leur nombre ne change jamais :
/// <list type="bullet">
/// <item>aucun décalage : les points d’origine ;</item>
/// <item>les deux extrémités bougent : tous les points suivent ;</item>
/// <item>une seule bouge, en spline : chaque point suit en proportion de sa place le long du lien ;</item>
/// <item>une seule bouge, en Manhattan : le coin voisin de la forme déplacée la suit le long de son segment, pour que
/// le lien reste en face d’elle. Si le tracé n’est plus possible (coin sous une forme, extrémité qui n’est plus en
/// face), le lien revient au tracé automatique (aucun point).</item>
/// </list>
/// </summary>
public static class WaypointMove
{
    /// <param name="routing">Tracé du lien.</param>
    /// <param name="start">Points de passage au début du geste.</param>
    /// <param name="source">Source, à sa position actuelle.</param>
    /// <param name="target">Cible, à sa position actuelle.</param>
    /// <param name="sourceMoves">Vrai si la source fait partie des formes déplacées.</param>
    /// <param name="targetMoves">Vrai si la cible fait partie des formes déplacées.</param>
    /// <param name="delta">Déplacement depuis le début du geste.</param>
    public static List<DiagramPoint> Apply(
        EdgeRouting routing, IReadOnlyList<DiagramPoint> start, DiagramNode source, DiagramNode target,
        bool sourceMoves, bool targetMoves, Vector2D delta)
    {
        if ((delta.X == 0 && delta.Y == 0) || start.Count == 0 || (!sourceMoves && !targetMoves))
            return [.. start];

        if (sourceMoves && targetMoves)
            return start.Select(point => Clamp(point.X + delta.X, point.Y + delta.Y)).ToList();

        if (routing != EdgeRouting.Manhattan)
        {
            // Spline : un point placé à la fraction t du lien suit la cible de t, la source de 1 − t.
            return start.Select((point, index) =>
            {
                var share = (index + 1d) / (start.Count + 1);
                var weight = targetMoves ? share : 1 - share;
                return Clamp(point.X + delta.X * weight, point.Y + delta.Y * weight);
            }).ToList();
        }

        var points = start.ToList();
        var moved = sourceMoves ? source : target;
        var index = sourceMoves ? 0 : points.Count - 1;
        var (left, top) = (moved.X - delta.X, moved.Y - delta.Y);
        var point = points[index];
        var withinX = point.X >= left && point.X <= left + moved.Width;
        var withinY = point.Y >= top && point.Y <= top + moved.Height;
        if (withinX && !withinY)
            points[index] = Clamp(point.X + delta.X, point.Y);
        else if (withinY && !withinX)
            points[index] = Clamp(point.X, point.Y + delta.Y);

        return IsValid(points, source, target) ? points : [];
    }

    /// <summary>
    /// Vrai si le tracé Manhattan est possible : coins alignés deux à deux, et chaque extrémité en face du coin voisin,
    /// hors de la forme.
    /// </summary>
    private static bool IsValid(List<DiagramPoint> points, DiagramNode source, DiagramNode target)
    {
        for (var index = 1; index < points.Count; index++)
        {
            if (!Near(points[index - 1].X, points[index].X) && !Near(points[index - 1].Y, points[index].Y))
                return false;
        }
        return Faces(source, points[0]) && Faces(target, points[^1]);
    }

    private static bool Faces(DiagramNode node, DiagramPoint point)
    {
        var withinX = point.X >= node.X && point.X <= node.X + node.Width;
        var withinY = point.Y >= node.Y && point.Y <= node.Y + node.Height;
        return withinX != withinY;
    }

    private static DiagramPoint Clamp(double x, double y) => new(Math.Max(0, x), Math.Max(0, y));

    private static bool Near(double first, double second) => Math.Abs(first - second) < 0.01;
}
