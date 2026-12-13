using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Tracé Manhattan d’un lien aux points d’attache fixés (<see cref="DiagramEdge.SourceAnchor"/>,
/// <see cref="DiagramEdge.TargetAnchor"/>) : chaque extrémité fixée vise l’aplomb de son rang et sort par son côté.
/// Sans coins réglés, le chemin est pris parmi ceux qui partent de ces côtés : le moins de coins, puis le plus court,
/// sauf si un chemin compatible a déjà été choisi (<see cref="ManhattanPathChoice"/>).
/// </summary>
internal static class AnchoredRoutes
{
    /// <summary>Vrai si le chemin part et arrive par les côtés fixés (toujours vrai sans point d’attache).</summary>
    public static bool IsAllowed(DiagramEdge edge, ManhattanPath path) =>
        (edge.SourceAnchor is not { } source || source.Side == path.Source) &&
        (edge.TargetAnchor is not { } target || target.Side == path.Target);

    /// <summary>Décalages et chemin du lien, ses points d’attache fixés appliqués.</summary>
    public static EdgeEndOffsets Apply(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets)
    {
        if (!edge.HasAnchors)
            return offsets;
        if (edge.SourceAnchor is { } sourceAnchor)
            offsets = offsets with { Source = EdgeAnchorGeometry.Offset(source, sourceAnchor) };
        if (edge.TargetAnchor is { } targetAnchor)
            offsets = offsets with { Target = EdgeAnchorGeometry.Offset(target, targetAnchor) };
        if (edge.HasWaypoints || offsets.Path is { } chosen && IsAllowed(edge, chosen))
            return offsets;
        return offsets with { Path = Simplest(edge, source, target, offsets) };
    }

    /// <summary>Chemin permis le plus simple (le moins de coins, puis le plus court), ou null si aucun n’est possible.</summary>
    private static ManhattanPath? Simplest(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets)
    {
        var start = NodeGeometry.GetCenter(source) + offsets.Source;
        var end = NodeGeometry.GetCenter(target) + offsets.Target;
        var (sourceBounds, targetBounds) = (NodeGeometry.GetBounds(source), NodeGeometry.GetBounds(target));
        ManhattanPath? best = null;
        var bestScore = (int.MaxValue, double.MaxValue);
        foreach (var path in ManhattanPaths.All)
        {
            if (!IsAllowed(edge, path) ||
                ManhattanPaths.Build(path, start, end, sourceBounds, targetBounds, offsets.Track) is not { } points ||
                !Keeps(edge.SourceAnchor, path.Source, start, points[0]) ||
                !Keeps(edge.TargetAnchor, path.Target, end, points[^1]))
                continue;
            var score = (points.Length, Length(start, points, end));
            if (score.CompareTo(bestScore) < 0)
                (best, bestScore) = (path, score);
        }
        return best;
    }

    /// <summary>Vrai si le premier (ou dernier) coin reste à l’aplomb du point d’attache fixé.</summary>
    private static bool Keeps(EdgeAnchor? anchor, NodeSide side, Point2D aim, Point2D corner) =>
        anchor is null ||
        (side is NodeSide.Top or NodeSide.Bottom ? Math.Abs(corner.X - aim.X) : Math.Abs(corner.Y - aim.Y)) < 0.01;

    /// <summary>Longueur du tracé, en ligne brisée orthogonale.</summary>
    private static double Length(Point2D start, Point2D[] points, Point2D end)
    {
        var length = 0d;
        var previous = start;
        foreach (var point in points.Append(end))
        {
            length += Math.Abs(point.X - previous.X) + Math.Abs(point.Y - previous.Y);
            previous = point;
        }
        return length;
    }
}
