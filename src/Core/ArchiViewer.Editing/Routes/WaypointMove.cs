using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Editing.Routes;

/// <summary>
/// Points de passage d’un lien pendant le déplacement de ses formes, calculés depuis ceux du début du geste. Le tracé
/// reste orthogonal :
/// <list type="bullet">
/// <item>aucun décalage : les points d’origine ;</item>
/// <item>les deux extrémités bougent : tous les points suivent ;</item>
/// <item>une seule bouge : le tracé est gardé, et un coude est ajouté près de la forme déplacée (le premier point
/// glisse à l’horizontale avec la source, ou un point suit la cible à l’horizontale du dernier).</item>
/// </list>
/// </summary>
public static class WaypointMove
{
    public static List<DiagramPoint> Apply(IReadOnlyList<DiagramPoint> start, bool sourceMoves, bool targetMoves, Vector2D delta)
    {
        if ((delta.X == 0 && delta.Y == 0) || start.Count == 0 || (!sourceMoves && !targetMoves))
            return [.. start];

        if (sourceMoves && targetMoves)
            return start.Select(point => Clamp(point.X + delta.X, point.Y + delta.Y)).ToList();

        var points = start.ToList();
        if (sourceMoves)
        {
            // La source arrive à la verticale du premier point : ce point glisse avec elle, puis rejoint l’ancien.
            var first = points[0];
            points.Insert(0, Clamp(first.X + delta.X, first.Y));
        }
        else
        {
            // La cible part à la verticale du dernier point : un point de plus la suit sur la même horizontale.
            var last = points[^1];
            points.Add(Clamp(last.X + delta.X, last.Y));
        }
        return Simplify(points);
    }

    private static DiagramPoint Clamp(double x, double y) => new(Math.Max(0, x), Math.Max(0, y));

    /// <summary>Retire les points doublés et les points intermédiaires alignés.</summary>
    private static List<DiagramPoint> Simplify(List<DiagramPoint> points)
    {
        var result = new List<DiagramPoint>();
        foreach (var point in points)
        {
            if (result.Count > 0 && Near(result[^1].X, point.X) && Near(result[^1].Y, point.Y))
                continue;
            if (result.Count >= 2 &&
                ((Near(result[^2].X, result[^1].X) && Near(result[^1].X, point.X)) ||
                 (Near(result[^2].Y, result[^1].Y) && Near(result[^1].Y, point.Y))))
                result[^1] = point;
            else
                result.Add(point);
        }
        return result;
    }

    private static bool Near(double first, double second) => Math.Abs(first - second) < 0.01;
}
