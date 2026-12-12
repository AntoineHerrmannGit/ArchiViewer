using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Écartement des liens qui arrivent au même endroit d’une forme, comme le ferait un dessinateur : chaque lien vise
/// le centre autant que possible, mais deux extrémités à moins de <see cref="Attraction"/> l’une de l’autre sont
/// réparties de part et d’autre, perpendiculairement à leur direction d’arrivée. L’ordre suit la position de l’autre
/// extrémité, pour ne pas croiser les liens près de la forme ; s’il laisse des liens se croiser, il est dénoué
/// (<see cref="EdgeEndUntangling"/>). Un lien Manhattan aux coins réglés ne bouge pas, ni une extrémité au point
/// d’attache fixé : elles sont fixes, et les autres liens s’en écartent.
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

    /// <summary>Formes des liens, écartées et dénouées (voir <see cref="Arrange"/>).</summary>
    public static IReadOnlyList<EdgeShape?> BuildAll(IEdgeShapeBuilder builder, IReadOnlyList<EdgeLink> links) =>
        Arrange(builder, links).Shapes;

    /// <summary>
    /// Formes des liens telles qu’elles sont dessinées. Un premier calcul sans décalage repère les extrémités trop
    /// proches, qui sont écartées ; leur ordre est ensuite dénoué (<see cref="EdgeEndUntangling"/>), puis les pistes des
    /// liens Manhattan qui se superposeraient sont séparées. Enfin, un lien Manhattan automatique qui passe sous une
    /// forme de <paramref name="obstacles"/> ou croise d’autres liens peut prendre un autre chemin
    /// (<see cref="ManhattanPathChoice"/>) ; l’écartement est alors refait. Si <paramref name="frozen"/> est donné
    /// (pendant un geste), les extrémités gardent l’ordre mémorisé et les liens leur chemin, sans dénouage ni choix.
    /// </summary>
    /// <param name="obstacles">Formes que les liens ne doivent pas traverser ; par défaut, celles des liens.</param>
    public static EdgeArrangement Arrange(
        IEdgeShapeBuilder builder, IReadOnlyList<EdgeLink> links, EdgeLayoutMemory? frozen = null,
        IReadOnlyList<DiagramNode>? obstacles = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(links);
        var paths = new ManhattanPath?[links.Count];
        if (frozen is not null)
        {
            for (var index = 0; index < links.Count; index++)
                paths[index] = frozen.Paths.TryGetValue(links[index].Edge.Id, out var path) ? path : null;
        }

        var traces = new TraceCache(builder, links);
        var (shapes, offsets, clusters) = Spread(traces, links, paths, untangle: frozen is null, frozen);
        if (frozen is null)
        {
            obstacles ??= links.SelectMany(link => new[] { link.Source, link.Target }).DistinctBy(node => node.Id).ToList();
            if (ManhattanPathChoice.Apply(traces, links, shapes, offsets, obstacles))
            {
                for (var index = 0; index < links.Count; index++)
                    paths[index] = offsets[index].Path;
                (shapes, _, clusters) = Spread(traces, links, paths, untangle: true, null);
            }
        }

        traces.Complete(shapes);
        var chosen = new Dictionary<Guid, ManhattanPath>();
        for (var index = 0; index < links.Count; index++)
        {
            if (paths[index] is { } path)
                chosen[links[index].Edge.Id] = path;
        }
        return new EdgeArrangement(shapes, new EdgeLayoutMemory(Ranks(links, clusters), chosen));
    }

    /// <summary>Formes avec les chemins donnés : écartement, dénouage (si demandé) et pistes.</summary>
    private static (EdgeShape?[] Shapes, EdgeEndOffsets[] Offsets, List<SpreadCluster> Clusters) Spread(
        TraceCache traces, IReadOnlyList<EdgeLink> links, ManhattanPath?[] paths, bool untangle, EdgeLayoutMemory? frozen)
    {
        var shapes = new EdgeShape?[links.Count];
        var offsets = new EdgeEndOffsets[links.Count];
        for (var index = 0; index < links.Count; index++)
        {
            offsets[index] = new EdgeEndOffsets(default, default, 0, paths[index]);
            shapes[index] = traces.Build(index, offsets[index]);
        }

        var clusters = CreateClusters(links, shapes, frozen);
        foreach (var cluster in clusters)
        {
            foreach (var (end, offset) in cluster.Offsets())
            {
                offsets[end.Link] = end.IsSource
                    ? offsets[end.Link] with { Source = offset }
                    : offsets[end.Link] with { Target = offset };
            }
        }
        for (var index = 0; index < links.Count; index++)
        {
            if (shapes[index] is not null && (offsets[index].Source.LengthSquared > 0 || offsets[index].Target.LengthSquared > 0))
                shapes[index] = traces.Build(index, offsets[index]) ?? shapes[index];
        }
        if (untangle)
            EdgeEndUntangling.Apply(traces, links, shapes, offsets, clusters);

        var tracks = ManhattanTrackSpreading.Compute(links, shapes, offsets);
        for (var index = 0; index < links.Count; index++)
        {
            if (shapes[index] is null || tracks[index] == 0)
                continue;
            offsets[index] = offsets[index] with { Track = tracks[index] };
            shapes[index] = traces.Build(index, offsets[index]) ?? shapes[index];
        }
        return (shapes, offsets, clusters);
    }

    /// <summary>Groupes d’extrémités à écarter, calculés sur les formes sans décalage (null : lien ignoré).</summary>
    private static List<SpreadCluster> CreateClusters(
        IReadOnlyList<EdgeLink> links, IReadOnlyList<EdgeShape?> shapes, EdgeLayoutMemory? frozen)
    {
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
            // Extrémités fixes : coins réglés d’un lien Manhattan, ou point d’attache fixé.
            var isFixed = edge.Routing == EdgeRouting.Manhattan && edge.HasWaypoints;
            var figure = shape.Figure;
            var start = figure.Start;
            var end = figure.Segments.Count > 0 ? figure.Segments[^1].End : start;
            var (first, last) = EdgeShapeAssembler.GetArrowDirections(figure);
            Add(source, new SpreadEnd(index, true, start, start - first, NodeGeometry.GetCenter(target), isFixed || edge.SourceAnchor is not null));
            Add(target, new SpreadEnd(index, false, end, end - last, NodeGeometry.GetCenter(source), isFixed || edge.TargetAnchor is not null));
        }

        var clusters = new List<SpreadCluster>();
        foreach (var (node, nodeEnds) in ends.Values)
        {
            foreach (var group in Clusters(nodeEnds))
            {
                if (Spread(node, group) is not { } cluster)
                    continue;
                if (frozen?.Ranks(node.Id, cluster.Order.Select(end => Key(links, end)).ToList()) is { } ranks)
                    cluster.Order = cluster.Order.Select((end, index) => (end, ranks[index])).OrderBy(pair => pair.Item2).Select(pair => pair.end).ToList();
                clusters.Add(cluster);
            }
        }
        return clusters;
    }

    private static EdgeEndKey Key(IReadOnlyList<EdgeLink> links, SpreadEnd end) => new(links[end.Link].Edge.Id, end.IsSource);

    /// <summary>Ordre final des extrémités de chaque groupe, par forme.</summary>
    private static Dictionary<Guid, Dictionary<EdgeEndKey, (int Group, int Rank)>> Ranks(IReadOnlyList<EdgeLink> links, List<SpreadCluster> clusters)
    {
        var ranks = new Dictionary<Guid, Dictionary<EdgeEndKey, (int Group, int Rank)>>();
        foreach (var cluster in clusters)
        {
            if (!ranks.TryGetValue(cluster.Node.Id, out var nodeRanks))
                ranks[cluster.Node.Id] = nodeRanks = [];
            var group = nodeRanks.Count == 0 ? 0 : nodeRanks.Values.Max(entry => entry.Group) + 1;
            for (var rank = 0; rank < cluster.Order.Count; rank++)
                nodeRanks[Key(links, cluster.Order[rank])] = (group, rank);
        }
        return ranks;
    }

    internal static EdgeShape? TryBuild(IEdgeShapeBuilder builder, EdgeLink link, EdgeEndOffsets offsets)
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
    /// sortir de la forme (voir <see cref="Places"/>). L’ordre ordinaire suit la position de l’autre forme.
    /// </summary>
    private static SpreadCluster? Spread(DiagramNode node, List<SpreadEnd> cluster)
    {
        var inward = new Vector2D(0, 0);
        foreach (var end in cluster)
        {
            if (end.Inward.LengthSquared > 1e-12)
                inward += end.Inward / end.Inward.Length;
        }
        if (inward.LengthSquared < 1e-12)
            return null;

        // Sens canonique : deux formes reliées par plusieurs liens les ordonnent de la même façon aux deux bouts.
        var tangent = inward.Perpendicular() / inward.Length;
        if (tangent.X < -1e-9 || (Math.Abs(tangent.X) <= 1e-9 && tangent.Y < 0))
            tangent = -tangent;

        var available = Math.Abs(tangent.X) * node.Width / 2 + Math.Abs(tangent.Y) * node.Height / 2 - BorderClearance;
        if (available <= 0)
            return null;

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
        return new SpreadCluster(node, tangent, Places(ordered.Count, available, taken), ordered);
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
