using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Dénouage : deux liens écartés sur un même côté d’une forme peuvent se croiser « en X » alors qu’en échangeant
/// leurs places ils seraient côte à côte. Pour chaque groupe d’extrémités écartées (<see cref="SpreadCluster"/>), on
/// essaie de réordonner ses extrémités sur les mêmes places (toutes les permutations jusqu’à
/// <see cref="MaximumPermuted"/> extrémités, les échanges de voisines au-delà). Seuls les liens du groupe sont
/// retracés, et l’ordre est gardé s’il retire des croisements, comptés comme les optimiseurs (une paire de liens
/// compte une fois, un croisement dans une forme commune aux deux est ignoré). À égalité, l’ordre ordinaire reste :
/// un diagramme sans nœud ne change pas.
/// </summary>
internal static class EdgeEndUntangling
{
    /// <summary>Extrémités d’un groupe au-delà desquelles seules les voisines sont échangées.</summary>
    public const int MaximumPermuted = 5;

    /// <summary>Tours au plus sur l’ensemble des groupes : un échange peut en permettre un autre.</summary>
    private const int Passes = 3;

    public static void Apply(
        TraceCache traces, IReadOnlyList<EdgeLink> links, EdgeShape?[] shapes, EdgeEndOffsets[] offsets,
        IReadOnlyList<SpreadCluster> clusters)
    {
        var lines = new List<Point2D>?[links.Count];
        var boxes = new Rect2D?[links.Count];
        for (var index = 0; index < links.Count; index++)
            (lines[index], boxes[index]) = LinkTraces.Trace(shapes[index]);

        // Nombre de réordonnancements, et sa valeur au dernier essai de chaque groupe : un groupe essayé depuis le dernier
        // changement prendrait la même décision, il n’est pas réessayé.
        var changes = 0;
        var triedAt = new Dictionary<SpreadCluster, int>(ReferenceEqualityComparer.Instance);

        for (var pass = 0; pass < Passes; pass++)
        {
            var improved = false;
            foreach (var cluster in clusters)
            {
                if (cluster.Order.Count < 2 || cluster.Positions.Distinct().Count() < 2 ||
                    triedAt.TryGetValue(cluster, out var tried) && tried == changes)
                    continue;
                triedAt[cluster] = changes;
                var members = cluster.Order.Select(end => end.Link).Distinct().ToArray();
                var best = Crossings(members, links, lines, boxes);
                if (best == 0)
                    continue;

                if (BestOrder(traces, links, offsets, lines, boxes, cluster, members, best) is not { } found)
                    continue;
                cluster.Order = found.Order;
                for (var rank = 0; rank < found.Order.Count; rank++)
                {
                    var (end, trace) = (found.Order[rank], found.Traces[rank]);
                    offsets[end.Link] = WithOffset(offsets[end.Link], end, cluster.Tangent * cluster.Positions[rank]);
                    (shapes[end.Link], lines[end.Link], boxes[end.Link]) = (trace.Shape, trace.Line, trace.Box);
                }
                improved = true;
                changes++;
            }
            if (!improved)
                break;
        }
    }

    /// <summary>
    /// Meilleur ordre du groupe s’il a moins de <paramref name="best"/> croisements (null sinon), avec les tracés de ses
    /// extrémités dans cet ordre. Une extrémité ne dépend que de sa place, et les liens hors du groupe ne bougent pas :
    /// les croisements d’un ordre sont la somme, pour chaque membre, de ses croisements avec les liens hors du groupe à
    /// sa place, et, pour chaque paire de membres, de leurs croisements à leurs deux places. Ces termes sont calculés
    /// une fois ; chaque ordre essayé n’est plus qu’une somme. À égalité, le premier ordre trouvé reste.
    /// </summary>
    private static (List<SpreadEnd> Order, CachedTrace[] Traces)? BestOrder(
        TraceCache traces, IReadOnlyList<EdgeLink> links, EdgeEndOffsets[] offsets, List<Point2D>?[] lines,
        Rect2D?[] boxes, SpreadCluster cluster, int[] members, int best)
    {
        var original = cluster.Order;
        var count = original.Count;
        // Tracé de chaque extrémité (rang dans l’ordre d’origine) à chaque place.
        var at = new CachedTrace?[count, count];
        var outside = new int[count, count];
        for (var end = 0; end < count; end++)
        {
            var link = original[end].Link;
            for (var place = 0; place < count; place++)
            {
                if (traces.Get(link, WithOffset(offsets[link], original[end], cluster.Tangent * cluster.Positions[place])) is not { } trace)
                    continue;
                at[end, place] = trace;
                for (var other = 0; other < links.Count; other++)
                {
                    if (Array.IndexOf(members, other) < 0 && lines[other] is { } line && boxes[other] is { } box &&
                        LinkTraces.Cross(links[link], trace.Line, trace.Box, links[other], line, box))
                        outside[end, place]++;
                }
            }
        }

        // Croisements de deux extrémités à deux places, mesurés depuis le lien d’indice le plus petit (comme le compte
        // initial) ; calculés à la demande.
        var pairs = new Dictionary<(int, int, int, int), bool>();
        bool Cross(int first, int firstPlace, int second, int secondPlace)
        {
            if (original[first].Link > original[second].Link)
                (first, firstPlace, second, secondPlace) = (second, secondPlace, first, firstPlace);
            var key = (first, firstPlace, second, secondPlace);
            if (!pairs.TryGetValue(key, out var crosses))
            {
                var (a, b) = (at[first, firstPlace]!, at[second, secondPlace]!);
                pairs[key] = crosses = LinkTraces.Cross(links[original[first].Link], a.Line, a.Box, links[original[second].Link], b.Line, b.Box);
            }
            return crosses;
        }

        (List<SpreadEnd> Order, int[] Places)? found = null;
        var places = new int[count];
        foreach (var candidate in Candidates(original))
        {
            // Place de chaque extrémité dans cet ordre ; un tracé impossible écarte l’ordre.
            var possible = true;
            for (var place = 0; place < count && possible; place++)
            {
                var end = original.IndexOf(candidate[place]);
                places[end] = place;
                possible = at[end, place] is not null;
            }
            if (!possible)
                continue;
            var crossings = 0;
            for (var end = 0; end < count && crossings < best; end++)
            {
                crossings += outside[end, places[end]];
                for (var other = end + 1; other < count; other++)
                {
                    if (Cross(end, places[end], other, places[other]))
                        crossings++;
                }
            }
            if (crossings < best)
            {
                best = crossings;
                found = (candidate, (int[])places.Clone());
            }
        }
        if (found is not { } kept)
            return null;
        var keptTraces = new CachedTrace[count];
        for (var end = 0; end < count; end++)
            keptTraces[kept.Places[end]] = at[end, kept.Places[end]]!;
        return (kept.Order, keptTraces);
    }

    private static EdgeEndOffsets WithOffset(EdgeEndOffsets offsets, SpreadEnd end, Vector2D offset) =>
        end.IsSource ? offsets with { Source = offset } : offsets with { Target = offset };

    /// <summary>Ordres essayés : toutes les permutations (sauf l’ordre actuel) jusqu’à <see cref="MaximumPermuted"/> extrémités, sinon les échanges de voisines.</summary>
    private static IEnumerable<List<SpreadEnd>> Candidates(List<SpreadEnd> order)
    {
        if (order.Count > MaximumPermuted)
        {
            for (var index = 0; index + 1 < order.Count; index++)
            {
                var swapped = order.ToList();
                (swapped[index], swapped[index + 1]) = (swapped[index + 1], swapped[index]);
                yield return swapped;
            }
            yield break;
        }
        foreach (var permutation in Permutations(order.Count).Skip(1))
            yield return permutation.Select(index => order[index]).ToList();
    }

    /// <summary>Permutations de 0..count−1 dans l’ordre lexicographique, l’identité en premier.</summary>
    private static IEnumerable<int[]> Permutations(int count)
    {
        var current = Enumerable.Range(0, count).ToArray();
        while (true)
        {
            yield return current.ToArray();
            var pivot = count - 2;
            while (pivot >= 0 && current[pivot] >= current[pivot + 1])
                pivot--;
            if (pivot < 0)
                yield break;
            var swap = count - 1;
            while (current[swap] <= current[pivot])
                swap--;
            (current[pivot], current[swap]) = (current[swap], current[pivot]);
            Array.Reverse(current, pivot + 1, count - pivot - 1);
        }
    }

    /// <summary>
    /// Paires de liens qui se croisent, dont l’un au moins est dans <paramref name="members"/> (une paire compte une
    /// fois, mesurée depuis le lien d’indice le plus petit quand les deux sont membres).
    /// </summary>
    private static int Crossings(int[] members, IReadOnlyList<EdgeLink> links, List<Point2D>?[] lines, Rect2D?[] boxes)
    {
        var count = 0;
        foreach (var first in members)
        {
            if (lines[first] is not { } a || boxes[first] is not { } firstBox)
                continue;
            for (var second = 0; second < links.Count; second++)
            {
                var member = Array.IndexOf(members, second) >= 0;
                if ((!member || second > first) && Cross(links, lines, boxes, first, a, firstBox, second))
                    count++;
            }
        }
        return count;
    }

    private static bool Cross(
        IReadOnlyList<EdgeLink> links, List<Point2D>?[] lines, Rect2D?[] boxes, int first, List<Point2D> a, Rect2D firstBox, int second) =>
        lines[second] is { } b && boxes[second] is { } secondBox &&
        LinkTraces.Cross(links[first], a, firstBox, links[second], b, secondBox);
}
