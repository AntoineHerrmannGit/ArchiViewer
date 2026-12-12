using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Chemins d’un lien Manhattan entre deux formes, à la manière des flèches coudées d’Excalidraw : pour un côté de
/// départ et un côté d’arrivée, le chemin le plus simple qui sort tout droit de chaque forme sur
/// <see cref="ExitLength"/> au moins, puis les relie sans repasser par elles. Les jambes restent à l’aplomb des
/// points visés (le centre, décalé par l’écartement des liens).
/// <list type="bullet">
/// <item>côtés qui se font face, avec assez d’espace : Z, piste au milieu de l’espace ; I si la piste serait trop
/// courte ;</item>
/// <item>côtés opposés qui ne se font pas face : quatre coins, par le couloir le plus court ;</item>
/// <item>côtés perpendiculaires : L (un coin) si possible, sinon trois coins ;</item>
/// <item>même côté : U, qui contourne la forme la plus avancée.</item>
/// </list>
/// </summary>
public static class ManhattanPaths
{
    /// <summary>Longueur minimale de la sortie droite d’un lien, avant son premier coin.</summary>
    public const double ExitLength = 24;

    private static readonly NodeSide[] Sides = [NodeSide.Bottom, NodeSide.Top, NodeSide.Right, NodeSide.Left];

    /// <summary>Les seize chemins, dans un ordre fixe.</summary>
    public static IReadOnlyList<ManhattanPath> All { get; } =
        Sides.SelectMany(source => Sides.Select(target => new ManhattanPath(source, target))).ToArray();

    /// <summary>Direction qui sort de la forme par ce côté.</summary>
    public static Vector2D Outward(NodeSide side) => side switch
    {
        NodeSide.Top => new Vector2D(0, -1),
        NodeSide.Right => new Vector2D(1, 0),
        NodeSide.Bottom => new Vector2D(0, 1),
        _ => new Vector2D(-1, 0),
    };

    /// <summary>Côté par lequel sort une direction (son axe dominant).</summary>
    public static NodeSide SideOf(Vector2D outward) =>
        Math.Abs(outward.X) > Math.Abs(outward.Y)
            ? outward.X > 0 ? NodeSide.Right : NodeSide.Left
            : outward.Y > 0 ? NodeSide.Bottom : NodeSide.Top;

    private static bool IsVertical(NodeSide side) => side is NodeSide.Top or NodeSide.Bottom;

    /// <summary>Vrai si les deux côtés sont opposés (un Z ou un I quand ils se font face).</summary>
    public static bool AreOpposite(ManhattanPath path) =>
        IsVertical(path.Source) == IsVertical(path.Target) && path.Source != path.Target;

    /// <summary>
    /// Coins du chemin entre les points visés <paramref name="start"/> (dans la source) et <paramref name="end"/>
    /// (dans la cible), ou null s’il est impossible (forme traversée, sortie trop courte, coordonnée négative). La piste
    /// d’un Z est décalée de <paramref name="track"/> depuis le milieu de l’espace.
    /// </summary>
    public static Point2D[]? Build(ManhattanPath path, Point2D start, Point2D end, Rect2D source, Rect2D target, double track = 0)
    {
        var (exitStart, exitEnd) = (Exit(path.Source, start, source), Exit(path.Target, end, target));
        Point2D[]? points;
        if (path.Source == path.Target)
            points = Around(path.Source, start, end, source, target);
        else if (AreOpposite(path))
            points = Facing(path, start, end, source, target, track) ?? Detour(path, exitStart, exitEnd, start, end, source, target);
        else
            points = Corner(path, start, end, exitStart, exitEnd);
        return points is not null && IsValid(path, points, start, end, source, target) ? points : null;
    }

    /// <summary>Point où la sortie droite atteint <see cref="ExitLength"/> hors de la forme, à l’aplomb du point visé.</summary>
    private static Point2D Exit(NodeSide side, Point2D aim, Rect2D bounds) => side switch
    {
        NodeSide.Top => new Point2D(aim.X, bounds.Top - ExitLength),
        NodeSide.Bottom => new Point2D(aim.X, bounds.Bottom + ExitLength),
        NodeSide.Left => new Point2D(bounds.Left - ExitLength, aim.Y),
        _ => new Point2D(bounds.Right + ExitLength, aim.Y),
    };

    /// <summary>Z (ou I) entre deux côtés qui se font face, si l’espace laisse deux sorties droites.</summary>
    private static Point2D[]? Facing(ManhattanPath path, Point2D start, Point2D end, Rect2D source, Rect2D target, double track)
    {
        var vertical = IsVertical(path.Source);
        var (from, to) = path.Source switch
        {
            NodeSide.Bottom => (source.Bottom, target.Top),
            NodeSide.Top => (target.Bottom, source.Top),
            NodeSide.Right => (source.Right, target.Left),
            _ => (target.Right, source.Left),
        };
        if (to - from < 2 * ExitLength)
            return null;
        var middle = (from + to) / 2 + track;
        return vertical
            ? ManhattanEdgeRouter.Legs(start.X, end.X, middle, vertical: true, source, target)
            : ManhattanEdgeRouter.Legs(start.Y, end.Y, middle, vertical: false, source, target);
    }

    /// <summary>Quatre coins entre deux côtés opposés qui ne se font pas face : par le couloir le plus court.</summary>
    private static Point2D[]? Detour(
        ManhattanPath path, Point2D exitStart, Point2D exitEnd, Point2D start, Point2D end, Rect2D source, Rect2D target)
    {
        var vertical = IsVertical(path.Source);
        var (aimFrom, aimTo) = vertical ? (start.X, end.X) : (start.Y, end.Y);
        var (lowA, highA, lowB, highB) = vertical
            ? (source.Left, source.Right, target.Left, target.Right)
            : (source.Top, source.Bottom, target.Top, target.Bottom);
        var corridors = new List<double> { Math.Min(lowA, lowB) - ExitLength, Math.Max(highA, highB) + ExitLength };
        if (lowB - highA >= 2 * ExitLength)
            corridors.Add((highA + lowB) / 2);
        if (lowA - highB >= 2 * ExitLength)
            corridors.Add((highB + lowA) / 2);
        var corridor = corridors.OrderBy(value => Math.Abs(aimFrom - value) + Math.Abs(value - aimTo)).First();
        return vertical
            ? [exitStart, new Point2D(corridor, exitStart.Y), new Point2D(corridor, exitEnd.Y), exitEnd]
            : [exitStart, new Point2D(exitStart.X, corridor), new Point2D(exitEnd.X, corridor), exitEnd];
    }

    /// <summary>L entre deux côtés perpendiculaires si le coin est au-delà des deux sorties, sinon trois coins.</summary>
    private static Point2D[] Corner(ManhattanPath path, Point2D start, Point2D end, Point2D exitStart, Point2D exitEnd)
    {
        var corner = IsVertical(path.Source) ? new Point2D(start.X, end.Y) : new Point2D(end.X, start.Y);
        if (Vector2D.Dot(corner - exitStart, Outward(path.Source)) >= -1e-9 &&
            Vector2D.Dot(corner - exitEnd, Outward(path.Target)) >= -1e-9)
            return [corner];
        return IsVertical(path.Source)
            ? [exitStart, new Point2D(exitEnd.X, exitStart.Y), exitEnd]
            : [exitStart, new Point2D(exitStart.X, exitEnd.Y), exitEnd];
    }

    /// <summary>U : les deux sorties du même côté, reliées au-delà de la forme la plus avancée.</summary>
    private static Point2D[]? Around(NodeSide side, Point2D start, Point2D end, Rect2D source, Rect2D target)
    {
        var line = side switch
        {
            NodeSide.Top => Math.Min(source.Top, target.Top) - ExitLength,
            NodeSide.Bottom => Math.Max(source.Bottom, target.Bottom) + ExitLength,
            NodeSide.Left => Math.Min(source.Left, target.Left) - ExitLength,
            _ => Math.Max(source.Right, target.Right) + ExitLength,
        };
        if (IsVertical(side))
            return Math.Abs(start.X - end.X) < 1 ? null : [new Point2D(start.X, line), new Point2D(end.X, line)];
        return Math.Abs(start.Y - end.Y) < 1 ? null : [new Point2D(line, start.Y), new Point2D(line, end.Y)];
    }

    /// <summary>
    /// Vrai si le chemin est orthogonal, à coordonnées positives, part et arrive par les bons côtés, et si chaque
    /// segment reste à l’écart des deux formes (sauf la sortie de chacune).
    /// </summary>
    private static bool IsValid(ManhattanPath path, Point2D[] waypoints, Point2D start, Point2D end, Rect2D source, Rect2D target)
    {
        if (waypoints.Any(point => point.X < 0 || point.Y < 0))
            return false;
        Point2D[] points = [start, .. waypoints, end];
        for (var index = 1; index < points.Length; index++)
        {
            if (Math.Abs(points[index].X - points[index - 1].X) > 0.01 && Math.Abs(points[index].Y - points[index - 1].Y) > 0.01)
                return false;
        }
        if (!Leaves(source, waypoints[0], path.Source) || !Leaves(target, waypoints[^1], path.Target))
            return false;

        // Hors des sorties, aucun segment n’approche les formes ; une sortie ne traverse pas l’autre forme.
        var (nearSource, nearTarget) = (Inflate(source, ExitLength - 1), Inflate(target, ExitLength - 1));
        var last = points.Length - 2;
        for (var index = 0; index <= last; index++)
        {
            var (a, b) = (points[index], points[index + 1]);
            if (index > 0 && Hits(a, b, nearSource))
                return false;
            if (index < last && Hits(a, b, nearTarget))
                return false;
            if ((index == 0 && Hits(a, b, target)) || (index == last && Hits(a, b, source)))
                return false;
        }
        return true;
    }

    /// <summary>Vrai si le coin est au-delà du côté de la forme, en face de lui.</summary>
    private static bool Leaves(Rect2D bounds, Point2D corner, NodeSide side) => side switch
    {
        NodeSide.Top => corner.Y < bounds.Top && corner.X >= bounds.Left && corner.X <= bounds.Right,
        NodeSide.Bottom => corner.Y > bounds.Bottom && corner.X >= bounds.Left && corner.X <= bounds.Right,
        NodeSide.Left => corner.X < bounds.Left && corner.Y >= bounds.Top && corner.Y <= bounds.Bottom,
        _ => corner.X > bounds.Right && corner.Y >= bounds.Top && corner.Y <= bounds.Bottom,
    };

    private static Rect2D Inflate(Rect2D bounds, double margin) =>
        new(bounds.X - margin, bounds.Y - margin, bounds.Width + 2 * margin, bounds.Height + 2 * margin);

    /// <summary>Vrai si le segment horizontal ou vertical [a, b] entre dans l’intérieur du rectangle.</summary>
    private static bool Hits(Point2D a, Point2D b, Rect2D bounds) =>
        Math.Max(a.X, b.X) > bounds.Left && Math.Min(a.X, b.X) < bounds.Right &&
        Math.Max(a.Y, b.Y) > bounds.Top && Math.Min(a.Y, b.Y) < bounds.Bottom;
}
