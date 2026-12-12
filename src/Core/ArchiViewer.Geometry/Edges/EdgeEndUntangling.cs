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

                var original = cluster.Order;
                var saved = members.Select(link => (offsets[link], shapes[link], lines[link], boxes[link])).ToArray();
                // Les liens hors du groupe ne bougent pas pendant l’essai des ordres : leurs croisements avec un tracé
                // donné d’un membre sont comptés une fois.
                var outside = new Dictionary<List<Point2D>, int>(ReferenceEqualityComparer.Instance);
                (List<SpreadEnd> Order, (EdgeEndOffsets, EdgeShape?, List<Point2D>?, Rect2D?)[] State)? found = null;
                foreach (var candidate in Candidates(original))
                {
                    cluster.Order = candidate;
                    if (Rebuild(traces, shapes, offsets, lines, boxes, cluster, members))
                    {
                        var crossings = Crossings(members, links, lines, boxes, outside);
                        if (crossings < best)
                        {
                            best = crossings;
                            found = (candidate, members.Select(link => (offsets[link], shapes[link], lines[link], boxes[link])).ToArray());
                        }
                    }
                    Restore(members, saved, shapes, offsets, lines, boxes);
                }

                cluster.Order = original;
                if (found is { } kept)
                {
                    cluster.Order = kept.Order;
                    Restore(members, kept.State, shapes, offsets, lines, boxes);
                    improved = true;
                    changes++;
                }
            }
            if (!improved)
                break;
        }
    }

    /// <summary>Applique l’ordre du groupe et retrace ses liens ; faux si un tracé devient impossible.</summary>
    private static bool Rebuild(
        TraceCache traces, EdgeShape?[] shapes, EdgeEndOffsets[] offsets,
        List<Point2D>?[] lines, Rect2D?[] boxes, SpreadCluster cluster, int[] members)
    {
        foreach (var (end, offset) in cluster.Offsets())
        {
            offsets[end.Link] = end.IsSource
                ? offsets[end.Link] with { Source = offset }
                : offsets[end.Link] with { Target = offset };
        }
        foreach (var link in members)
        {
            if (traces.Get(link, offsets[link]) is not { } trace)
                return false;
            (shapes[link], lines[link], boxes[link]) = (trace.Shape, trace.Line, trace.Box);
        }
        return true;
    }

    private static void Restore(
        int[] members, (EdgeEndOffsets Offsets, EdgeShape? Shape, List<Point2D>? Line, Rect2D? Box)[] state,
        EdgeShape?[] shapes, EdgeEndOffsets[] offsets, List<Point2D>?[] lines, Rect2D?[] boxes)
    {
        for (var index = 0; index < members.Length; index++)
            (offsets[members[index]], shapes[members[index]], lines[members[index]], boxes[members[index]]) = state[index];
    }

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
    /// fois). <paramref name="outside"/> garde, par tracé d’un membre, ses croisements avec les liens hors du groupe.
    /// </summary>
    private static int Crossings(
        int[] members, IReadOnlyList<EdgeLink> links, List<Point2D>?[] lines, Rect2D?[] boxes,
        Dictionary<List<Point2D>, int>? outside = null)
    {
        var count = 0;
        foreach (var first in members)
        {
            if (lines[first] is not { } a || boxes[first] is not { } firstBox)
                continue;
            if (outside is null || !outside.TryGetValue(a, out var external))
            {
                external = 0;
                for (var second = 0; second < links.Count; second++)
                {
                    if (Array.IndexOf(members, second) < 0 && Cross(links, lines, boxes, first, a, firstBox, second))
                        external++;
                }
                outside?.Add(a, external);
            }
            count += external;
            // Deux membres : la paire compte une fois, mesurée depuis le lien d’indice le plus petit.
            foreach (var second in members)
            {
                if (second > first && Cross(links, lines, boxes, first, a, firstBox, second))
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
