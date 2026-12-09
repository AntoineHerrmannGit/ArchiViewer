using ArchiViewer.Layout.Layered.Model;

namespace ArchiViewer.Layout.Layered.Placement;

/// <summary>
/// Abscisse du centre de chaque sommet. L’ordre des étages et les écarts minimaux sont respectés ; chaque sommet se
/// rapproche au mieux de la moyenne de ses voisins (régression isotone : le meilleur compromis exact pour un étage),
/// en balayant les étages vers le bas puis vers le haut. Les points de passage pèsent davantage, pour que les liens
/// longs restent droits.
/// </summary>
internal static class HorizontalPlacement
{
    public static double[] Compute(LayeredGraph graph, LayeredLayoutOptions options)
    {
        var x = new double[graph.Vertices.Count];
        foreach (var order in graph.Ranks)
        {
            var offsets = Offsets(graph, order, options);
            for (var index = 0; index < order.Count; index++)
                x[order[index]] = offsets[index];
        }

        for (var pass = 0; pass < options.PlacementPasses; pass++)
        {
            for (var rank = 1; rank < graph.Ranks.Count; rank++)
                Place(graph, rank, x, options, up: true, down: false);
            for (var rank = graph.Ranks.Count - 2; rank >= 0; rank--)
                Place(graph, rank, x, options, up: false, down: true);
        }
        for (var rank = 0; rank < graph.Ranks.Count; rank++)
            Place(graph, rank, x, options, up: true, down: true);

        // Le bord gauche le plus à gauche est sur la marge.
        var left = graph.Vertices.Select((vertex, index) => x[index] - vertex.Width / 2).DefaultIfEmpty(0).Min();
        for (var index = 0; index < x.Length; index++)
            x[index] += options.Margin - left;
        return x;
    }

    private static void Place(LayeredGraph graph, int rank, double[] x, LayeredLayoutOptions options, bool up, bool down)
    {
        var order = graph.Ranks[rank];
        if (order.Count == 0)
            return;

        var offsets = Offsets(graph, order, options);
        var targets = new double[order.Count];
        var weights = new double[order.Count];
        for (var index = 0; index < order.Count; index++)
        {
            var vertex = order[index];
            var neighbours = new List<int>();
            if (up)
                neighbours.AddRange(graph.Up[vertex].Select(segment => graph.Segments[segment].Upper));
            if (down)
                neighbours.AddRange(graph.Down[vertex].Select(segment => graph.Segments[segment].Lower));

            var weight = graph.Vertices[vertex].IsDummy ? options.DummyWeight : 1;
            var (desired, total) = neighbours.Count == 0
                ? (x[vertex], 0.01)
                : (neighbours.Average(neighbour => x[neighbour]), weight * neighbours.Count);
            targets[index] = desired - offsets[index];
            weights[index] = total;
        }

        var fitted = IsotonicRegression.Fit(targets, weights);
        for (var index = 0; index < order.Count; index++)
            x[order[index]] = fitted[index] + offsets[index];
    }

    /// <summary>Position de chaque sommet quand l’étage est serré au plus près à partir de 0.</summary>
    private static double[] Offsets(LayeredGraph graph, List<int> order, LayeredLayoutOptions options)
    {
        var offsets = new double[order.Count];
        for (var index = 1; index < order.Count; index++)
        {
            var (previous, current) = (graph.Vertices[order[index - 1]], graph.Vertices[order[index]]);
            var spacing = previous.IsDummy || current.IsDummy ? options.EdgeSpacing : options.NodeSpacing;
            offsets[index] = offsets[index - 1] + (previous.Width + current.Width) / 2 + spacing;
        }
        return offsets;
    }
}
