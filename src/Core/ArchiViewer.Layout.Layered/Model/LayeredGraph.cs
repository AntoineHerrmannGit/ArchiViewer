using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Layout.Layered.Model;

/// <summary>
/// Graphe en étages : chaque forme est à son étage, chaque lien est découpé en morceaux entre étages voisins, avec
/// un point de passage à chaque étage franchi. <see cref="Ranks"/> donne l’ordre de gauche à droite de chaque étage.
/// </summary>
internal sealed class LayeredGraph
{
    private LayeredGraph() { }

    public List<LayeredVertex> Vertices { get; } = [];

    /// <summary>Sommets de chaque étage, de gauche à droite ; l’étage 0 est en haut.</summary>
    public List<List<int>> Ranks { get; } = [];

    public List<LayerSegment> Segments { get; } = [];

    public List<LayeredChain> Chains { get; } = [];

    /// <summary>Morceaux qui arrivent sur chaque sommet par le haut.</summary>
    public List<List<int>> Up { get; } = [];

    /// <summary>Morceaux qui partent de chaque sommet vers le bas.</summary>
    public List<List<int>> Down { get; } = [];

    /// <summary>
    /// Construit le graphe d’un diagramme sans dépendance circulaire, d’après l’étage de chaque forme (0 en bas).
    /// </summary>
    public static LayeredGraph Build(DiagramDocument document, IReadOnlyDictionary<Guid, int> floors)
    {
        var graph = new LayeredGraph();
        var top = floors.Count == 0 ? 0 : floors.Values.Max();
        for (var rank = 0; rank <= top; rank++)
            graph.Ranks.Add([]);

        var vertexOf = new Dictionary<Guid, int>();
        for (var index = 0; index < document.Nodes.Count; index++)
        {
            var node = document.Nodes[index];
            vertexOf[node.Id] = graph.AddVertex(new LayeredVertex(node.Id, top - floors[node.Id], node.Width, node.Height, index));
        }

        foreach (var edge in document.Edges)
        {
            if (!vertexOf.TryGetValue(edge.SourceId, out var upper) || !vertexOf.TryGetValue(edge.TargetId, out var lower) || upper == lower)
                continue;

            var segments = new List<int>();
            var chain = graph.Chains.Count;
            var current = upper;
            for (var rank = graph.Vertices[upper].Rank + 1; rank < graph.Vertices[lower].Rank; rank++)
            {
                var dummy = graph.AddVertex(new LayeredVertex(null, rank, 0, 0, int.MaxValue));
                segments.Add(graph.AddSegment(current, dummy, chain));
                current = dummy;
            }
            segments.Add(graph.AddSegment(current, lower, chain));
            graph.Chains.Add(new LayeredChain(edge.Id, segments));
        }
        return graph;
    }

    private int AddVertex(LayeredVertex vertex)
    {
        Vertices.Add(vertex);
        Up.Add([]);
        Down.Add([]);
        Ranks[vertex.Rank].Add(Vertices.Count - 1);
        return Vertices.Count - 1;
    }

    private int AddSegment(int upper, int lower, int chain)
    {
        Segments.Add(new LayerSegment(upper, lower, chain));
        var index = Segments.Count - 1;
        Down[upper].Add(index);
        Up[lower].Add(index);
        return index;
    }
}
