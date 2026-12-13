using ArchiViewer.Layout.Layered.Model;

namespace ArchiViewer.Layout.Layered.Placement;

/// <summary>
/// Placement « en colonnes » : un lien ne se décale qu’une fois. Un lien qui franchit plusieurs étages descend tout
/// droit sous sa source, prend une seule piste horizontale, puis descend tout droit jusqu’à sa cible ; son tracé a
/// donc au plus deux points de passage. Ses points de passage sont rattachés à la source (au-dessus du décalage) ou
/// à la cible (en dessous), à l’aplomb de leur point d’attache : chaque forme et ses colonnes forment un bloc rigide.
/// Les blocs gardent l’ordre des étages et leurs écarts, puis se rapprochent de leurs voisins.
/// </summary>
internal static class ColumnPlacement
{
    /// <summary>Passes de rapprochement des blocs.</summary>
    private const int BalancePasses = 60;

    /// <param name="graph">Graphe en étages, dans l’ordre choisi par la réduction des croisements.</param>
    /// <param name="initial">Placement libre (<see cref="HorizontalPlacement"/>), qui guide les choix.</param>
    public static LayerPlacement Compute(LayeredGraph graph, double[] initial, LayeredLayoutOptions options)
    {
        var vertexCount = graph.Vertices.Count;
        var owner = new int[vertexCount];
        var columnKey = new double[vertexCount];
        for (var vertex = 0; vertex < vertexCount; vertex++)
            owner[vertex] = vertex;
        foreach (var chain in graph.Chains)
            TieColumns(graph, chain, initial, owner, columnKey);

        // Chaque étage est rangé par bloc : les colonnes se placent là où pend leur forme.
        var ranks = graph.Ranks
            .Select(order => order
                .OrderBy(vertex => initial[owner[vertex]])
                .ThenBy(vertex => owner[vertex])
                .ThenBy(vertex => columnKey[vertex])
                .ThenBy(vertex => vertex)
                .ToList())
            .ToList();
        var position = new int[vertexCount];
        foreach (var order in ranks)
        {
            for (var index = 0; index < order.Count; index++)
                position[order[index]] = index;
        }

        // Points d’attache sur les formes, dans l’ordre des voisins ; une colonne est à l’aplomb du sien.
        var topOffsets = new double[graph.Segments.Count];
        var bottomOffsets = new double[graph.Segments.Count];
        var offset = new double[vertexCount];
        for (var vertex = 0; vertex < vertexCount; vertex++)
        {
            if (graph.Vertices[vertex].IsDummy)
                continue;
            Spread(graph, vertex, graph.Down[vertex], segment => position[graph.Segments[segment].Lower], bottomOffsets);
            Spread(graph, vertex, graph.Up[vertex], segment => position[graph.Segments[segment].Upper], topOffsets);
        }
        foreach (var chain in graph.Chains)
        {
            if (chain.Segments.Count < 2)
                continue;
            var (first, last) = (chain.Segments[0], chain.Segments[^1]);
            var (source, target) = (graph.Segments[first].Upper, graph.Segments[last].Lower);
            foreach (var segment in chain.Segments.Skip(1))
            {
                var dummy = graph.Segments[segment].Upper;
                offset[dummy] = owner[dummy] == source ? bottomOffsets[first] : topOffsets[last];
            }
        }

        // Contraintes entre blocs voisins dans un étage : écart minimal entre les bords.
        var gaps = new Dictionary<(int Left, int Right), double>();
        foreach (var order in ranks)
        {
            for (var index = 1; index < order.Count; index++)
            {
                var (before, after) = (order[index - 1], order[index]);
                if (owner[before] == owner[after])
                    continue;
                var spacing = graph.Vertices[before].IsDummy || graph.Vertices[after].IsDummy ? options.EdgeSpacing : options.NodeSpacing;
                var gap = offset[before] + graph.Vertices[before].Width / 2 + spacing + graph.Vertices[after].Width / 2 - offset[after];
                var key = (owner[before], owner[after]);
                gaps[key] = Math.Max(gaps.GetValueOrDefault(key, double.MinValue), gap);
            }
        }

        var blocks = Enumerable.Range(0, vertexCount).Where(vertex => owner[vertex] == vertex)
            .OrderBy(vertex => initial[vertex]).ThenBy(vertex => vertex).ToList();
        var predecessors = blocks.ToDictionary(block => block, _ => new List<(int Block, double Gap)>());
        var successors = blocks.ToDictionary(block => block, _ => new List<(int Block, double Gap)>());
        foreach (var ((before, after), gap) in gaps)
        {
            predecessors[after].Add((before, gap));
            successors[before].Add((after, gap));
        }

        // Liens entre blocs : chacun tire les deux blocs l’un vers l’autre.
        var pulls = blocks.ToDictionary(block => block, _ => new List<(int Other, double Own, double Far)>());
        for (var segment = 0; segment < graph.Segments.Count; segment++)
        {
            var (upper, lower) = (graph.Segments[segment].Upper, graph.Segments[segment].Lower);
            var (upperBlock, lowerBlock) = (owner[upper], owner[lower]);
            if (upperBlock == lowerBlock)
                continue;
            var upperPort = graph.Vertices[upper].IsDummy ? offset[upper] : bottomOffsets[segment];
            var lowerPort = graph.Vertices[lower].IsDummy ? offset[lower] : topOffsets[segment];
            pulls[upperBlock].Add((lowerBlock, upperPort, lowerPort));
            pulls[lowerBlock].Add((upperBlock, lowerPort, upperPort));
        }

        var x = new double[vertexCount];
        foreach (var block in blocks)
            x[block] = Math.Max(initial[block], predecessors[block].Select(p => x[p.Block] + p.Gap).DefaultIfEmpty(double.MinValue).Max());

        for (var pass = 0; pass < BalancePasses; pass++)
        {
            var sequence = pass % 2 == 0 ? blocks : Enumerable.Reverse(blocks);
            foreach (var block in sequence)
            {
                var desired = pulls[block].Count == 0
                    ? x[block]
                    : pulls[block].Average(pull => x[pull.Other] + pull.Far - pull.Own);
                var low = predecessors[block].Select(p => x[p.Block] + p.Gap).DefaultIfEmpty(double.MinValue).Max();
                var high = successors[block].Select(s => x[s.Block] - s.Gap).DefaultIfEmpty(double.MaxValue).Min();
                x[block] = Math.Clamp(desired, low, Math.Max(low, high));
            }
        }

        var centers = new double[vertexCount];
        for (var vertex = 0; vertex < vertexCount; vertex++)
            centers[vertex] = x[owner[vertex]] + offset[vertex];
        var left = graph.Vertices.Select((vertex, index) => centers[index] - vertex.Width / 2).DefaultIfEmpty(0).Min();
        for (var vertex = 0; vertex < vertexCount; vertex++)
            centers[vertex] += options.Margin - left;

        var topPorts = new double[graph.Segments.Count];
        var bottomPorts = new double[graph.Segments.Count];
        for (var segment = 0; segment < graph.Segments.Count; segment++)
        {
            var (upper, lower) = (graph.Segments[segment].Upper, graph.Segments[segment].Lower);
            bottomPorts[segment] = graph.Vertices[upper].IsDummy ? centers[upper] : centers[upper] + bottomOffsets[segment];
            topPorts[segment] = graph.Vertices[lower].IsDummy ? centers[lower] : centers[lower] + topOffsets[segment];
        }
        return new LayerPlacement(centers, topPorts, bottomPorts);
    }

    /// <summary>
    /// Rattache les points de passage d’un lien long : ceux du dessus à la source, ceux du dessous à la cible. La
    /// coupure retenue est celle où ils s’écartent le moins du placement libre.
    /// </summary>
    private static void TieColumns(LayeredGraph graph, LayeredChain chain, double[] initial, int[] owner, double[] columnKey)
    {
        var dummies = chain.Segments.Skip(1).Select(segment => graph.Segments[segment].Upper).ToList();
        if (dummies.Count == 0)
            return;
        var source = graph.Segments[chain.Segments[0]].Upper;
        var target = graph.Segments[chain.Segments[^1]].Lower;

        var (bestCut, bestCost) = (dummies.Count, double.MaxValue);
        for (var cut = dummies.Count; cut >= 0; cut--)
        {
            var cost = dummies.Select((dummy, index) => Math.Abs(initial[dummy] - initial[index < cut ? source : target])).Sum();
            if (cost < bestCost - 0.5)
                (bestCut, bestCost) = (cut, cost);
        }
        for (var index = 0; index < dummies.Count; index++)
        {
            owner[dummies[index]] = index < bestCut ? source : target;
            columnKey[dummies[index]] = index < bestCut ? initial[dummies[0]] : initial[dummies[^1]];
        }
    }

    /// <summary>Décalages des points d’attache sur un bord, répartis régulièrement dans l’ordre des voisins.</summary>
    private static void Spread(LayeredGraph graph, int vertex, List<int> segments, Func<int, int> positionOf, double[] offsets)
    {
        var sorted = segments.OrderBy(positionOf).ThenBy(segment => graph.Segments[segment].Chain).ToList();
        var width = graph.Vertices[vertex].Width;
        for (var index = 0; index < sorted.Count; index++)
            offsets[sorted[index]] = -width / 2 + width * (index + 1) / (sorted.Count + 1);
    }
}
