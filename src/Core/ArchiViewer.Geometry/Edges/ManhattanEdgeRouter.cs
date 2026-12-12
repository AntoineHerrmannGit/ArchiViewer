using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Tracé orthogonal. Ses points de passage sont ses coins ; ses extrémités partent à angle droit des formes. Le tracé
/// automatique vise le centre de la cible et varie continûment avec la position des formes :
/// <list type="bullet">
/// <item>l’une au-dessus de l’autre, même en biais (le tracé ne change de sens que lorsque les formes se mettent côte
/// à côte, pour ne pas sauter quand une forme glisse sous l’autre) : départ vertical depuis le point de la
/// source le plus proche de l’aplomb du centre de la cible, piste horizontale au milieu de l’espace qui les sépare,
/// arrivée verticale au centre de la cible. Si ce centre est en face de la source, le tracé est un segment droit ;</item>
/// <item>côte à côte : de même, à l’horizontale ;</item>
/// <item>formes chevauchées : un seul coin.</item>
/// </list>
/// Chaque segment a une poignée qui le déplace perpendiculairement ; un segment relié à une forme reste en face d’elle,
/// sauf s’il part d’un point d’attache fixé (<see cref="AnchoredRoutes"/>) : il n’a alors pas de poignée.
/// </summary>
public sealed class ManhattanEdgeRouter : IEdgeRouter
{
    /// <summary>Longueur visible minimale d’un segment pour qu’il ait une poignée.</summary>
    private const double MinimumHandleLength = 12;

    /// <summary>
    /// Espace entre deux formes en dessous duquel le tracé par défaut préfère passer de l’autre côté : deux sorties
    /// droites (<see cref="ManhattanPaths.ExitLength"/>).
    /// </summary>
    private const double MinimumGap = 2 * ManhattanPaths.ExitLength;

    /// <summary>Marge entre un segment relié à une forme et le coin de celle-ci.</summary>
    private const double SideMargin = 8;

    public EdgeRouting Routing => EdgeRouting.Manhattan;

    public IReadOnlyList<Point2D> GetWaypoints(SingleTargetRoute route) =>
        route.Waypoints
        ?? (route.Edge.HasWaypoints
            ? route.Edge.Waypoints.Select(point => new Point2D(point.X, point.Y)).ToArray()
            : GetAutomaticWaypoints(route.Start, route.End, NodeGeometry.GetBounds(route.Source), NodeGeometry.GetBounds(route.Target)));

    /// <summary>
    /// Tracé Manhattan complet, dont chaque segment est horizontal ou vertical : coins réglés ou automatiques (calculés
    /// depuis les centres décalés par <paramref name="offsets"/>), départ et arrivée à angle droit vers le premier et le
    /// dernier coin. Le tracé automatique suit le chemin choisi (<see cref="EdgeEndOffsets.Path"/>) s’il est possible,
    /// sinon le tracé par défaut. Des coins réglés qu’on ne peut plus rejoindre à angle droit cèdent la place au tracé automatique ;
    /// en dernier recours, un seul coin relie les deux centres.
    /// </summary>
    public static SingleTargetRoute CreateRoute(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets)
    {
        offsets = AnchoredRoutes.Apply(edge, source, target, offsets);
        var start = NodeGeometry.GetCenter(source) + offsets.Source;
        var end = NodeGeometry.GetCenter(target) + offsets.Target;
        if (edge.HasWaypoints)
        {
            var points = edge.Waypoints.Select(point => new Point2D(point.X, point.Y)).ToArray();
            if (TryAttach(source, points[0], start, out var first) && TryAttach(target, points[^1], end, out var last)
                && IsOrthogonal([first, .. points, last]))
                return new(edge, source, target, first, last, points);
        }

        var (sourceBounds, targetBounds) = (NodeGeometry.GetBounds(source), NodeGeometry.GetBounds(target));
        var automatic = (offsets.Path is { } path ? ManhattanPaths.Build(path, start, end, sourceBounds, targetBounds, offsets.Track) : null)
            ?? GetAutomaticWaypoints(start, end, sourceBounds, targetBounds, offsets.Track);
        TryAttach(source, automatic[0], start, out var from);
        TryAttach(target, automatic[^1], end, out var to);
        if (IsOrthogonal([from, .. automatic, to]))
            return new(edge, source, target, from, to, automatic);

        return new(edge, source, target, start, end, [new Point2D(end.X, start.Y)]);
    }

    /// <summary>
    /// Point de la forme d’où l’on rejoint <paramref name="corner"/> à angle droit : à sa verticale si le coin est au-dessus
    /// ou en dessous de la forme, à son horizontale s’il est à côté. Sinon <paramref name="fallback"/>, et faux.
    /// </summary>
    private static bool TryAttach(DiagramNode node, Point2D corner, Point2D fallback, out Point2D attachment)
    {
        var withinX = corner.X >= node.X && corner.X <= node.X + node.Width;
        var withinY = corner.Y >= node.Y && corner.Y <= node.Y + node.Height;
        attachment = withinX && !withinY ? new Point2D(corner.X, fallback.Y)
            : withinY && !withinX ? new Point2D(fallback.X, corner.Y)
            : fallback;
        return withinX != withinY;
    }

    /// <summary>Vrai si chaque segment est horizontal ou vertical.</summary>
    private static bool IsOrthogonal(IReadOnlyList<Point2D> points)
    {
        for (var index = 1; index < points.Count; index++)
        {
            if (Math.Abs(points[index].X - points[index - 1].X) > 0.01 && Math.Abs(points[index].Y - points[index - 1].Y) > 0.01)
                return false;
        }
        return true;
    }

    /// <summary>
    /// Coins du tracé automatique entre <paramref name="start"/> et <paramref name="end"/> ; la piste est au milieu de
    /// l’espace entre les formes, décalée de <paramref name="track"/>.
    /// </summary>
    public static Point2D[] GetAutomaticWaypoints(Point2D start, Point2D end, Rect2D source, Rect2D target, double track = 0)
    {
        var gapX = Math.Max(target.Left - source.Right, source.Left - target.Right);
        var gapY = Math.Max(target.Top - source.Bottom, source.Top - target.Bottom);
        // Une piste a besoin d’espace : en dessous de MinimumGap, on préfère l’autre sens s’il en a davantage.
        var vertical = gapY >= MinimumGap || (gapY > 0 && gapX < MinimumGap);
        if (vertical)
        {
            var middle = source.Bottom <= target.Top ? (source.Bottom + target.Top) / 2 : (target.Bottom + source.Top) / 2;
            return Legs(start.X, end.X, middle + track, vertical: true, source, target);
        }
        if (gapX > 0)
        {
            var middle = source.Right <= target.Left ? (source.Right + target.Left) / 2 : (target.Right + source.Left) / 2;
            return Legs(start.Y, end.Y, middle + track, vertical: false, source, target);
        }

        var corner = Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y)
            ? new Point2D(end.X, start.Y)
            : new Point2D(start.X, end.Y);
        return corner == start || corner == end
            ? [new Point2D((start.X + end.X) / 2, (start.Y + end.Y) / 2)]
            : [corner];
    }

    /// <summary>
    /// Coins d’un tracé à deux jambes parallèles (verticales si <paramref name="vertical"/>) reliées par une piste en
    /// <paramref name="track"/> : la jambe de la source en <paramref name="from"/>, celle de la cible en
    /// <paramref name="to"/>. Si la piste serait plus courte que <see cref="MinimumHandleLength"/>, le lien devient un
    /// segment droit, à mi-chemin des deux jambes, pourvu qu’il reste en face des deux formes.
    /// </summary>
    public static Point2D[] Legs(double from, double to, double track, bool vertical, Rect2D source, Rect2D target)
    {
        Point2D At(double along) => vertical ? new Point2D(along, track) : new Point2D(track, along);
        if (Math.Abs(from - to) < MinimumHandleLength)
        {
            var middle = (from + to) / 2;
            var (sourceLow, sourceSize, targetLow, targetSize) = vertical
                ? (source.Left, source.Width, target.Left, target.Width)
                : (source.Top, source.Height, target.Top, target.Height);
            if (Faces(middle, sourceLow, sourceSize) && Faces(middle, targetLow, targetSize))
                return [At(middle)];
        }
        return Distinct(At(from), At(to));
    }

    private static bool Faces(double value, double low, double size)
    {
        var margin = Math.Min(SideMargin, size / 2);
        return value >= low + margin - 0.01 && value <= low + size - margin + 0.01;
    }

    /// <summary>Points du tracé, extrémités comprises, sans doublons consécutifs.</summary>
    public Point2D[] GetRoutePoints(SingleTargetRoute route)
    {
        var waypoints = GetWaypoints(route);
        var points = new List<Point2D>(waypoints.Count + 2) { route.Start };
        foreach (var point in waypoints)
        {
            if (points[^1] != point)
                points.Add(point);
        }
        if (points[^1] != route.End)
            points.Add(route.End);
        return points.ToArray();
    }

    public IReadOnlyList<PathSegment2D> BuildSegments(SingleTargetRoute route)
    {
        var points = GetRoutePoints(route);
        var segments = new PathSegment2D[points.Length - 1];
        for (var index = 1; index < points.Length; index++)
            segments[index - 1] = new LineSegment2D(points[index]);
        return segments;
    }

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
            // Un segment relié à un point d’attache fixé n’a pas de poignée : on déplace l’extrémité elle-même.
            if (index == 0 && route.Edge.SourceAnchor is not null || index + 2 == points.Count && route.Edge.TargetAnchor is not null)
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

        // Une jambe reliée à une seule forme est attirée par le milieu de son côté : exactement sur lui, ou à 32 px
        // au moins.
        if (!straight && handle == 0)
            value = Attract(value, route.Source, horizontal);
        else if (!straight && handle + 2 == points.Count)
            value = Attract(value, route.Target, horizontal);

        var initial = horizontal ? from.Y : from.X;
        var waypoints = Moved(points, handle, horizontal, value);
        if (IsReachable(waypoints, route.Source, route.Target, ManhattanPaths.ExitLength))
            return waypoints;

        // Le segment s’arrête avant qu’un coin passe sous une forme ou trop près d’elle : la position atteignable la plus
        // proche de la demande, entre la position de départ et celle-ci.
        var margin = IsReachable(Moved(points, handle, horizontal, initial), route.Source, route.Target, ManhattanPaths.ExitLength)
            ? ManhattanPaths.ExitLength
            : 0;
        var (low, high) = (0d, 1d);
        for (var step = 0; step < 40; step++)
        {
            var middle = (low + high) / 2;
            if (IsReachable(Moved(points, handle, horizontal, initial + (value - initial) * middle), route.Source, route.Target, margin))
                low = middle;
            else
                high = middle;
        }
        return Moved(points, handle, horizontal, Math.Round(initial + (value - initial) * low, 2));
    }

    /// <summary>Coins du tracé une fois le segment <paramref name="handle"/> placé à <paramref name="value"/>.</summary>
    private static Point2D[] Moved(List<Point2D> points, int handle, bool horizontal, double value)
    {
        var waypoints = points.Skip(1).Take(points.Count - 2).ToArray();
        foreach (var index in new[] { handle - 1, handle })
        {
            if (index < 0 || index >= waypoints.Length)
                continue;
            waypoints[index] = horizontal ? waypoints[index] with { Y = value } : waypoints[index] with { X = value };
        }
        return waypoints;
    }

    /// <summary>
    /// Vrai si le premier et le dernier coin se rejoignent à angle droit depuis leur forme, à <paramref name="margin"/>
    /// au moins de celle-ci, et si aucun coin n’est sous l’une des deux formes.
    /// </summary>
    private static bool IsReachable(Point2D[] waypoints, DiagramNode source, DiagramNode target, double margin)
    {
        if (!Reaches(source, waypoints[0], margin) || !Reaches(target, waypoints[^1], margin))
            return false;
        return waypoints.All(point => !Inside(source, point) && !Inside(target, point));
    }

    private static bool Reaches(DiagramNode node, Point2D corner, double margin)
    {
        var withinX = corner.X >= node.X && corner.X <= node.X + node.Width;
        var withinY = corner.Y >= node.Y && corner.Y <= node.Y + node.Height;
        if (withinX == withinY)
            return false;
        var distance = withinX
            ? Math.Max(node.Y - corner.Y, corner.Y - node.Y - node.Height)
            : Math.Max(node.X - corner.X, corner.X - node.X - node.Width);
        return distance >= margin;
    }

    private static bool Inside(DiagramNode node, Point2D point) =>
        point.X > node.X && point.X < node.X + node.Width && point.Y > node.Y && point.Y < node.Y + node.Height;

    /// <summary>Départ, coins et arrivée, sans retirer de doublons (les indices des segments en dépendent).</summary>
    private List<Point2D> Corners(SingleTargetRoute route) => [route.Start, .. GetWaypoints(route), route.End];

    /// <summary>
    /// Position d’une jambe sur le côté de <paramref name="node"/> : le milieu si elle en est à moins de la moitié de
    /// <see cref="EdgeEndSpreading.Attraction"/>, sinon au moins à cette distance du milieu, si elle reste en face de la
    /// forme ; sinon le milieu.
    /// </summary>
    private static double Attract(double value, DiagramNode node, bool horizontal)
    {
        var (low, size) = horizontal ? (node.Y, node.Height) : (node.X, node.Width);
        var centre = low + size / 2;
        var distance = Math.Abs(value - centre);
        if (distance >= EdgeEndSpreading.Attraction)
            return value;
        if (distance < EdgeEndSpreading.Attraction / 2)
            return centre;
        var pushed = centre + Math.Sign(value - centre) * EdgeEndSpreading.Attraction;
        return Math.Abs(KeepFacing(pushed, node, horizontal) - pushed) < 1e-9 ? pushed : centre;
    }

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
