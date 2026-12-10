namespace ArchiViewer.Persistence.Import.Dot;

/// <summary>Graphe DOT lu : orienté ou non, attributs du graphe, nœuds dans l’ordre d’apparition, arêtes.</summary>
public sealed class DotGraph(bool directed, string? name)
{
    public bool Directed { get; } = directed;

    public string? Name { get; } = name;

    public Dictionary<string, DotToken> Attributes { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<DotNode> Nodes { get; } = [];

    public Dictionary<string, DotNode> NodesById { get; } = new(StringComparer.Ordinal);

    public List<DotEdge> Edges { get; } = [];
}
