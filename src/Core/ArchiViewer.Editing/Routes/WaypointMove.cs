using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Editing.Routes;

/// <summary>
/// Points de passage réglés d’un lien pendant le déplacement de ses formes, calculés depuis ceux du début du geste.
/// Leur nombre ne change jamais :
/// <list type="bullet">
/// <item>aucun décalage : les points d’origine ;</item>
/// <item>les deux extrémités bougent : tous les points suivent ;</item>
/// <item>une seule bouge, en spline : chaque point suit en proportion de sa place le long du lien ;</item>
/// <item>une seule bouge, en Manhattan, avec un segment droit ou un Z (deux jambes reliées aux formes par une piste) :
/// chaque jambe suit sa forme, la piste reste en place ; le lien devient droit si la piste est trop courte (voir
/// <see cref="MoveLegs"/>) ;</item>
/// <item>une seule bouge, en Manhattan : les pistes restent en place ; le coin voisin de la forme déplacée la suit le
/// long de sa piste, pour viser toujours le même point d’elle. La piste ne s’écarte que si la forme vient à moins de
/// 24 px. Si le tracé n’est plus possible, le lien revient au tracé automatique (aucun point).</item>
/// </list>
/// </summary>
public static class WaypointMove
{
    /// <summary>Marge entre un segment relié à une forme et le coin de celle-ci.</summary>
    private const double SideMargin = 8;

    /// <summary>Distance gardée entre une piste et la forme déplacée : la sortie droite d’un lien.</summary>
    private const double Clearance = ManhattanPaths.ExitLength;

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

        if (Legs(start, source, target, sourceMoves, delta) is { } vertical)
            return MoveLegs(start, vertical, source, target, sourceMoves, delta);

        // Le coin voisin de la forme déplacée la suit le long de sa piste, pour viser toujours le même point d’elle ;
        // la piste elle-même reste en place, sauf si la forme vient trop près d’elle.
        var moved = sourceMoves ? source : target;
        var other = sourceMoves ? target : source;
        var (left, top) = (moved.X - delta.X, moved.Y - delta.Y);
        var points = start.ToList();
        var index = sourceMoves ? 0 : points.Count - 1;
        var neighbour = sourceMoves ? 1 : points.Count - 2;
        var point = points[index];
        var withinX = point.X >= left && point.X <= left + moved.Width;
        var withinY = point.Y >= top && point.Y <= top + moved.Height;
        if (withinX && !withinY)
        {
            var track = Clear(point.Y, top, moved.Y, moved.Height);
            if (!StaysBeside(point.Y, track, other.Y, other.Height))
                return [];
            points[index] = new DiagramPoint(point.X + delta.X, track);
            if (neighbour >= 0 && neighbour < points.Count && neighbour != index && Near(points[neighbour].Y, point.Y))
                points[neighbour] = points[neighbour] with { Y = track };
        }
        else if (withinY && !withinX)
        {
            var track = Clear(point.X, left, moved.X, moved.Width);
            if (!StaysBeside(point.X, track, other.X, other.Width))
                return [];
            points[index] = new DiagramPoint(track, point.Y + delta.Y);
            if (neighbour >= 0 && neighbour < points.Count && neighbour != index && Near(points[neighbour].X, point.X))
                points[neighbour] = points[neighbour] with { X = track };
        }

        points = points.Select(candidate => Clamp(candidate.X, candidate.Y)).ToList();
        return IsValid(points, source, target) ? points : [];
    }

    /// <summary>
    /// Vrai si une piste repoussée de <paramref name="before"/> à <paramref name="after"/> reste du même côté de l’autre
    /// forme, à <see cref="Clearance"/> au moins : elle ne la traverse pas pour passer de l’autre côté.
    /// </summary>
    private static bool StaysBeside(double before, double after, double low, double size)
    {
        if (Near(before, after))
            return true;
        return before < low ? after <= low - Clearance
            : before > low + size ? after >= low + size + Clearance
            : false;
    }

    /// <summary>
    /// Position d’une piste qui était hors du côté [<paramref name="before"/> ; + taille] de la forme, une fois celle-ci
    /// en <paramref name="after"/> : inchangée si la forme en reste à <see cref="Clearance"/> au moins, sinon à cette
    /// distance, du même côté qu’au début.
    /// </summary>
    private static double Clear(double track, double before, double after, double size) =>
        track < before
            ? Math.Min(track, after - Clearance)
            : Math.Max(track, after + size + Clearance);

    /// <summary>
    /// Sens d’un tracé à deux jambes au début du geste : un segment droit (un coin, en face des deux formes) ou un Z
    /// (deux coins sur une même piste, l’un en face de la source, l’autre en face de la cible). Vrai si les jambes sont
    /// verticales, faux si elles sont horizontales, null pour un autre tracé.
    /// </summary>
    private static bool? Legs(IReadOnlyList<DiagramPoint> points, DiagramNode source, DiagramNode target, bool sourceMoves, Vector2D delta)
    {
        if (points.Count is < 1 or > 2)
            return null;
        var (sourceX, sourceY) = sourceMoves ? (source.X - delta.X, source.Y - delta.Y) : (source.X, source.Y);
        var (targetX, targetY) = sourceMoves ? (target.X, target.Y) : (target.X - delta.X, target.Y - delta.Y);
        var (first, last) = (points[0], points[^1]);
        bool Vertical() => Near(first.Y, last.Y)
            && Within(first.X, sourceX, source.Width) && !Within(first.Y, sourceY, source.Height)
            && Within(last.X, targetX, target.Width) && !Within(last.Y, targetY, target.Height);
        bool Horizontal() => Near(first.X, last.X)
            && Within(first.Y, sourceY, source.Height) && !Within(first.X, sourceX, source.Width)
            && Within(last.Y, targetY, target.Height) && !Within(last.X, targetX, target.Width);
        return Vertical() ? true : Horizontal() ? false : null;
    }

    /// <summary>
    /// Tracé à deux jambes pendant le déplacement d’une de ses formes. Chaque jambe suit sa forme (celles d’un segment
    /// droit partent de lui, pour garder l’écart avec les autres liens) et la piste reste en place, repoussée seulement si la forme vient à moins
    /// de 24 px. Le tracé devient droit quand la piste est trop courte (<see cref="ManhattanEdgeRouter.Legs"/>).
    /// </summary>
    private static List<DiagramPoint> MoveLegs(
        IReadOnlyList<DiagramPoint> start, bool vertical, DiagramNode source, DiagramNode target, bool sourceMoves, Vector2D delta)
    {
        var moved = sourceMoves ? source : target;
        var other = sourceMoves ? target : source;
        var (first, last) = (start[0], start[^1]);
        var sourceBounds = NodeGeometry.GetBounds(source);
        var targetBounds = NodeGeometry.GetBounds(target);

        double Along(DiagramPoint point) => vertical ? point.X : point.Y;
        var shift = vertical ? delta.X : delta.Y;
        var from = Along(first) + (sourceMoves ? shift : 0);
        var to = Along(last) + (sourceMoves ? 0 : shift);

        var trackStart = vertical ? first.Y : first.X;
        var (movedBefore, movedAfter, movedSize) = vertical
            ? (moved.Y - delta.Y, moved.Y, moved.Height)
            : (moved.X - delta.X, moved.X, moved.Width);
        var track = Clear(trackStart, movedBefore, movedAfter, movedSize);
        if (!StaysBeside(trackStart, track, vertical ? other.Y : other.X, vertical ? other.Height : other.Width))
            return [];

        var points = ManhattanEdgeRouter.Legs(from, to, track, vertical, sourceBounds, targetBounds)
            .Select(point => Clamp(point.X, point.Y))
            .ToList();
        return IsValid(points, source, target) ? points : [];
    }

    private static bool Within(double value, double low, double size) => value >= low && value <= low + size;

    /// <summary>
    /// Coins du tracé Manhattan automatique entre deux formes, à figer au début d’un déplacement : ils restent ensuite
    /// en place comme ceux d’un tracé réglé.
    /// </summary>
    public static List<DiagramPoint> Automatic(DiagramNode source, DiagramNode target) =>
        Automatic(new DiagramEdge { SourceId = source.Id, TargetId = target.Id, Routing = EdgeRouting.Manhattan },
            source, target, EdgeEndOffsets.None);

    /// <summary>
    /// Coins du tracé Manhattan automatique tel qu’il est dessiné, écarté des autres liens par <paramref name="offsets"/>.
    /// </summary>
    public static List<DiagramPoint> Automatic(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets) =>
        (ManhattanEdgeRouter.CreateRoute(edge, source, target, offsets).Waypoints ?? [])
            .Select(point => Clamp(point.X, point.Y))
            .ToList();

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
