using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Tracé orthogonal. Ses points de passage sont ses coins ; ses extrémités partent à angle droit des formes. Le tracé
/// automatique dépend de la position des formes :
/// <list type="bullet">
/// <item>l’une au-dessus de l’autre : deux coins, le segment du milieu à mi-hauteur de l’espace qui les sépare ;</item>
/// <item>côte à côte : de même, à mi-largeur ;</item>
/// <item>en biais (ou chevauchées) : un seul coin, en partant dans la direction dominante.</item>
/// </list>
/// Chaque segment a une poignée qui le déplace perpendiculairement ; un segment relié à une forme reste en face d’elle.
/// </summary>
public sealed class ManhattanEdgeRouter : IEdgeRouter
{
    /// <summary>Longueur visible minimale d’un segment pour qu’il ait une poignée.</summary>
    private const double MinimumHandleLength = 12;

    /// <summary>Marge entre un segment relié à une forme et le coin de celle-ci.</summary>
    private const double SideMargin = 8;

    public EdgeRouting Routing => EdgeRouting.Manhattan;

    public IReadOnlyList<Point2D> GetWaypoints(SingleTargetRoute route) =>
        route.Edge.HasWaypoints
            ? route.Edge.Waypoints.Select(point => new Point2D(point.X, point.Y)).ToArray()
            : GetAutomaticWaypoints(route.Start, route.End, NodeGeometry.GetBounds(route.Source), NodeGeometry.GetBounds(route.Target));

    /// <summary>Coins du tracé automatique entre <paramref name="start"/> et <paramref name="end"/>.</summary>
    public static Point2D[] GetAutomaticWaypoints(Point2D start, Point2D end, Rect2D source, Rect2D target)
    {
        var overlapX = source.Left < target.Right && target.Left < source.Right;
        var overlapY = source.Top < target.Bottom && target.Top < source.Bottom;
        if (overlapX && !overlapY)
        {
            var middle = source.Bottom <= target.Top ? (source.Bottom + target.Top) / 2 : (target.Bottom + source.Top) / 2;
            return Distinct(new Point2D(start.X, middle), new Point2D(end.X, middle));
        }
        if (overlapY && !overlapX)
        {
            var middle = source.Right <= target.Left ? (source.Right + target.Left) / 2 : (target.Right + source.Left) / 2;
            return Distinct(new Point2D(middle, start.Y), new Point2D(middle, end.Y));
        }

        var corner = Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y)
            ? new Point2D(end.X, start.Y)
            : new Point2D(start.X, end.Y);
        return corner == start || corner == end
            ? [new Point2D((start.X + end.X) / 2, (start.Y + end.Y) / 2)]
            : [corner];
    }

    /// <summary>Points du tracé, extrémités comprises, sans doublons consécutifs.</summary>
    public Point2D[] GetRoutePoints(SingleTargetRoute route)
    {
        var points = new List<Point2D> { route.Start };
        foreach (var point in GetWaypoints(route).Append(route.End))
        {
            if (points[^1] != point)
                points.Add(point);
        }
        return points.ToArray();
    }

    public IReadOnlyList<PathSegment2D> BuildSegments(SingleTargetRoute route) =>
        GetRoutePoints(route).Skip(1).Select(point => (PathSegment2D)new LineSegment2D(point)).ToArray();

    public IReadOnlyList<EdgeEditHandle> GetEditHandles(SingleTargetRoute route)
    {
        var points = Corners(route);
        var (source, target) = (NodeGeometry.GetBounds(route.Source), NodeGeometry.GetBounds(route.Target));
        var handles = new List<EdgeEditHandle>();
        for (var index = 0; index + 1 < points.Count; index++)
        {
            var (from, to) = (points[index], points[index + 1]);
            var length = (to - from).Length;
            if (length < MinimumHandleLength)
                continue;

            // Partie visible : hors de la source au départ, hors de la cible à l’arrivée.
            var (low, high) = (0d, 1d);
            if (index == 0)
                low = ExitParameter(from, to, source);
            if (index + 2 == points.Count)
                high = 1 - ExitParameter(to, from, target);
            if ((high - low) * length < MinimumHandleLength)
                continue;
            var middle = (low + high) / 2;
            handles.Add(new EdgeEditHandle(index, from + (to - from) * middle));
        }
        return handles;
    }

    public IReadOnlyList<Point2D>? DragEditHandle(SingleTargetRoute route, int handle, Point2D point)
    {
        var points = Corners(route);
        if (handle < 0 || handle + 1 >= points.Count)
            return null;

        var (from, to) = (points[handle], points[handle + 1]);
        var horizontal = IsHorizontal(from, to);
        var value = horizontal ? point.Y : point.X;

        // Un segment relié à une forme reste en face d’elle, à l’écart de ses coins.
        // Un seul coin aligné avec les deux extrémités (tracé droit) : il reste en face des deux formes.
        var straight = points.Count == 3 && IsHorizontal(points[0], points[1]) == horizontal && IsHorizontal(points[1], points[2]) == horizontal;
        if (handle == 0 || straight)
            value = KeepFacing(value, route.Source, horizontal);
        if (handle + 2 == points.Count || straight)
            value = KeepFacing(value, route.Target, horizontal);

        var waypoints = points.Skip(1).Take(points.Count - 2).ToArray();
        foreach (var index in new[] { handle - 1, handle })
        {
            if (index < 0 || index >= waypoints.Length)
                continue;
            waypoints[index] = horizontal ? waypoints[index] with { Y = value } : waypoints[index] with { X = value };
        }
        return waypoints;
    }

    /// <summary>Départ, coins et arrivée, sans retirer de doublons (les indices des segments en dépendent).</summary>
    private List<Point2D> Corners(SingleTargetRoute route) => [route.Start, .. GetWaypoints(route), route.End];

    private static double KeepFacing(double value, DiagramNode node, bool horizontal)
    {
        var (low, size) = horizontal ? (node.Y, node.Height) : (node.X, node.Width);
        var margin = Math.Min(SideMargin, size / 2);
        return Math.Clamp(value, low + margin, low + size - margin);
    }

    /// <summary>Paramètre (0 à 1) où le segment de <paramref name="inside"/> vers <paramref name="outside"/> sort du rectangle.</summary>
    private static double ExitParameter(Point2D inside, Point2D outside, Rect2D bounds)
    {
        var (low, high) = (0d, 1d);
        for (var step = 0; step < 30; step++)
        {
            var middle = (low + high) / 2;
            var point = inside + (outside - inside) * middle;
            if (point.X >= bounds.Left && point.X <= bounds.Right && point.Y >= bounds.Top && point.Y <= bounds.Bottom)
                low = middle;
            else
                high = middle;
        }
        return Contains(bounds, inside) ? high : 0;
    }

    private static bool IsHorizontal(Point2D from, Point2D to) =>
        Math.Abs(from.Y - to.Y) < 0.01 && Math.Abs(from.X - to.X) >= 0.01;

    private static bool Contains(Rect2D bounds, Point2D point) =>
        point.X >= bounds.Left && point.X <= bounds.Right && point.Y >= bounds.Top && point.Y <= bounds.Bottom;

    private static Point2D[] Distinct(Point2D first, Point2D second) => first == second ? [first] : [first, second];
}
