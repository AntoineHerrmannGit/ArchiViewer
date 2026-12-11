using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Écartement des liens qui arrivent au même endroit d’une forme, comme le ferait un dessinateur : chaque lien vise
/// le centre autant que possible, mais deux extrémités à moins de <see cref="Spacing"/> l’une de l’autre sont
/// réparties de part et d’autre, perpendiculairement à leur direction d’arrivée. L’ordre suit la position de l’autre
/// extrémité, pour ne pas croiser les liens près de la forme. Les extrémités raccordées à un point de passage sont
/// laissées telles quelles (la mise en page les a déjà séparées).
/// </summary>
public static class EdgeEndSpreading
{
    /// <summary>Écart visé entre deux extrémités voisines (pixels).</summary>
    public const double Spacing = 16;

    /// <summary>Distance gardée entre un point visé décalé et le bord de la forme (coin arrondi compris).</summary>
    private const double BorderClearance = ShapeOutlines.RectangleCornerRadius + 2;

    /// <summary>Formes des liens, écartées : un premier calcul sans décalage repère les extrémités trop proches.</summary>
    public static IReadOnlyList<EdgeShape?> BuildAll(IEdgeShapeBuilder builder, IReadOnlyList<EdgeLink> links)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(links);
        var shapes = new EdgeShape?[links.Count];
        for (var index = 0; index < links.Count; index++)
            shapes[index] = TryBuild(builder, links[index], EdgeEndOffsets.None);

        var offsets = Compute(links, shapes);
        for (var index = 0; index < links.Count; index++)
        {
            if (shapes[index] is not null && !offsets[index].IsNone)
                shapes[index] = TryBuild(builder, links[index], offsets[index]) ?? shapes[index];
        }
        return shapes;
    }

    /// <summary>Décalages de chaque lien, calculés sur leurs formes sans décalage (null : lien ignoré).</summary>
    public static EdgeEndOffsets[] Compute(IReadOnlyList<EdgeLink> links, IReadOnlyList<EdgeShape?> shapes)
    {
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(shapes);
        var ends = new Dictionary<Guid, (DiagramNode Node, List<SpreadEnd> Ends)>();
        void Add(DiagramNode node, SpreadEnd end)
        {
            if (!ends.TryGetValue(node.Id, out var entry))
                ends[node.Id] = entry = (node, []);
            entry.Ends.Add(end);
        }

        for (var index = 0; index < links.Count; index++)
        {
            var (edge, source, target) = (links[index].Edge, links[index].Source, links[index].Target);
            if (shapes[index] is not { } shape || source.Id == target.Id || (edge.HasWaypoints && edge.Routing == EdgeRouting.Manhattan))
                continue;
            var figure = shape.Figure;
            var start = figure.Start;
            var end = figure.Segments.Count > 0 ? figure.Segments[^1].End : start;
            var (first, last) = EdgeShapeAssembler.GetArrowDirections(figure);
            Add(source, new SpreadEnd(index, true, start, start - first, NodeGeometry.GetCenter(target)));
            Add(target, new SpreadEnd(index, false, end, end - last, NodeGeometry.GetCenter(source)));
        }

        var sourceOffsets = new Vector2D[links.Count];
        var targetOffsets = new Vector2D[links.Count];
        foreach (var (node, nodeEnds) in ends.Values)
        {
            foreach (var cluster in Clusters(nodeEnds))
            {
                foreach (var (end, offset) in Spread(node, cluster))
                {
                    if (end.IsSource)
                        sourceOffsets[end.Link] = offset;
                    else
                        targetOffsets[end.Link] = offset;
                }
            }
        }

        var result = new EdgeEndOffsets[links.Count];
        for (var index = 0; index < links.Count; index++)
            result[index] = new EdgeEndOffsets(sourceOffsets[index], targetOffsets[index]);
        return result;
    }

    private static EdgeShape? TryBuild(IEdgeShapeBuilder builder, EdgeLink link, EdgeEndOffsets offsets)
    {
        try
        {
            return builder.Build(link.Edge, link.Source, link.Target, offsets);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Groupes d’extrémités reliées de proche en proche par une distance inférieure à l’écart visé.</summary>
    private static IEnumerable<List<SpreadEnd>> Clusters(List<SpreadEnd> ends)
    {
        var parent = Enumerable.Range(0, ends.Count).ToArray();
        int Find(int index) => parent[index] == index ? index : parent[index] = Find(parent[index]);
        for (var first = 0; first < ends.Count; first++)
        {
            for (var second = first + 1; second < ends.Count; second++)
            {
                if ((ends[first].Point - ends[second].Point).Length < Spacing)
                    parent[Find(first)] = Find(second);
            }
        }
        return Enumerable.Range(0, ends.Count)
            .GroupBy(Find)
            .Where(group => group.Count() > 1)
            .Select(group => group.Select(index => ends[index]).ToList());
    }

    /// <summary>
    /// Répartit un groupe le long de la perpendiculaire à la direction d’arrivée moyenne, centré sur le point visé,
    /// sans sortir de la forme : l’écart se resserre si le côté est trop court.
    /// </summary>
    private static IEnumerable<(SpreadEnd End, Vector2D Offset)> Spread(DiagramNode node, List<SpreadEnd> cluster)
    {
        var inward = new Vector2D(0, 0);
        foreach (var end in cluster)
        {
            if (end.Inward.LengthSquared > 1e-12)
                inward += end.Inward / end.Inward.Length;
        }
        if (inward.LengthSquared < 1e-12)
            yield break;

        // Sens canonique : deux formes reliées par plusieurs liens les ordonnent de la même façon aux deux bouts.
        var tangent = inward.Perpendicular() / inward.Length;
        if (tangent.X < -1e-9 || (Math.Abs(tangent.X) <= 1e-9 && tangent.Y < 0))
            tangent = -tangent;

        var available = Math.Abs(tangent.X) * node.Width / 2 + Math.Abs(tangent.Y) * node.Height / 2 - BorderClearance;
        if (available <= 0)
            yield break;

        var center = NodeGeometry.GetCenter(node);
        var ordered = cluster
            .OrderBy(end => Vector2D.Dot(end.Far - center, tangent))
            .ThenBy(end => end.Link)
            .ThenBy(end => end.IsSource)
            .ToList();
        var step = Math.Min(Spacing, 2 * available / (ordered.Count - 1));
        for (var index = 0; index < ordered.Count; index++)
            yield return (ordered[index], tangent * ((index - (ordered.Count - 1) / 2.0) * step));
    }
}
