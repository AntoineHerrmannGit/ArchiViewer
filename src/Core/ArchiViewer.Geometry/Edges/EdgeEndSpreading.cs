using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Écartement des liens qui arrivent au même endroit d’une forme, comme le ferait un dessinateur : chaque lien vise
/// le centre autant que possible, mais deux extrémités à moins de <see cref="Attraction"/> l’une de l’autre sont
/// réparties de part et d’autre, perpendiculairement à leur direction d’arrivée. L’ordre suit la position de l’autre
/// extrémité, pour ne pas croiser les liens près de la forme. Un lien Manhattan aux coins réglés ne bouge pas : ses
/// extrémités sont fixes, et les autres liens s’en écartent.
/// </summary>
public static class EdgeEndSpreading
{
    /// <summary>
    /// Distance au point attracteur (le centre visé, au milieu du côté pour un lien Manhattan) : une extrémité est
    /// exactement sur lui, ou à cette distance au moins.
    /// </summary>
    public const double Attraction = 32;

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

        // Puis les pistes des liens Manhattan qui se superposeraient sont séparées.
        var tracks = ManhattanTrackSpreading.Compute(links, shapes, offsets);
        for (var index = 0; index < links.Count; index++)
        {
            if (shapes[index] is not null && tracks[index] != 0)
                shapes[index] = TryBuild(builder, links[index], offsets[index] with { Track = tracks[index] }) ?? shapes[index];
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
            if (shapes[index] is not { } shape || source.Id == target.Id)
                continue;
            var isFixed = edge.Routing == EdgeRouting.Manhattan && edge.HasWaypoints;
            var figure = shape.Figure;
            var start = figure.Start;
            var end = figure.Segments.Count > 0 ? figure.Segments[^1].End : start;
            var (first, last) = EdgeShapeAssembler.GetArrowDirections(figure);
            Add(source, new SpreadEnd(index, true, start, start - first, NodeGeometry.GetCenter(target), isFixed));
            Add(target, new SpreadEnd(index, false, end, end - last, NodeGeometry.GetCenter(source), isFixed));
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
                if ((ends[first].Point - ends[second].Point).Length < Attraction)
                    parent[Find(first)] = Find(second);
            }
        }
        return Enumerable.Range(0, ends.Count)
            .GroupBy(Find)
            .Where(group => group.Count() > 1 && group.Any(index => !ends[index].Fixed))
            .Select(group => group.Select(index => ends[index]).ToList());
    }

    /// <summary>
    /// Répartit un groupe le long de la perpendiculaire à la direction d’arrivée moyenne, autour du point visé, sans
    /// sortir de la forme (voir <see cref="Places"/>).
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
            .Where(end => !end.Fixed)
            .OrderBy(end => Vector2D.Dot(end.Far - center, tangent))
            .ThenBy(end => end.Link)
            .ThenBy(end => end.IsSource)
            .ToList();
        var taken = cluster
            .Where(end => end.Fixed)
            .Select(end => Vector2D.Dot(end.Point - center, tangent))
            .ToList();

        var positions = Places(ordered.Count, available, taken);
        for (var index = 0; index < ordered.Count; index++)
            yield return (ordered[index], tangent * positions[index]);
    }

    /// <summary>
    /// Places, croissantes, de <paramref name="count"/> extrémités libres le long du côté, comptées depuis le point
    /// attracteur (le centre visé). Une extrémité est exactement sur lui, ou à <see cref="Attraction"/> au moins de lui
    /// et des autres : les places sont prises dans l’ordre 0, +32, −32, +64, −64… tant qu’elles restent sur la forme et
    /// à 32 px au moins des extrémités fixes. La même règle vaut avec ou sans extrémité fixe : quand un lien devient
    /// fixe (au début d’un déplacement), les autres gardent leur place. S’il n’y a pas assez de places, les dernières
    /// extrémités se confondent sur la place la plus proche du point attracteur.
    /// </summary>
    private static double[] Places(int count, double available, List<double> taken)
    {
        var slotCount = (int)Math.Floor(available / Attraction + 1e-9);
        var slots = Enumerable.Range(-slotCount, 2 * slotCount + 1).Select(rank => rank * Attraction).ToList();
        bool Free(double slot) => taken.All(other => Math.Abs(other - slot) >= Attraction - 1e-9);
        bool Shared(double slot) => taken.All(other => Math.Abs(other - slot) < 0.01 || Math.Abs(other - slot) >= Attraction - 1e-9);
        var chosen = slots.Where(Free).OrderBy(Math.Abs).ThenByDescending(slot => slot).Take(count).ToList();
        if (chosen.Count < count)
        {
            // Plus de places libres : les dernières extrémités se confondent sur la place la plus proche du point
            // attracteur, déjà prise ou fixe, ou à défaut avec l’extrémité fixe la plus proche de lui.
            var merge = slots.Where(Shared).OrderBy(Math.Abs).ThenByDescending(slot => slot)
                .Select(slot => (double?)slot).FirstOrDefault() ?? taken.OrderBy(Math.Abs).First();
            chosen.AddRange(Enumerable.Repeat(merge, count - chosen.Count));
        }
        chosen.Sort();
        return chosen.ToArray();
    }
}
