namespace ArchiViewer.Persistence.Import.Dot;

/// <summary>Attributs par défaut des nœuds et des arêtes dans un graphe ou un sous-graphe (copiés à l’entrée d’un sous-graphe).</summary>
public sealed class DotScope
{
    public Dictionary<string, DotToken> Node { get; private init; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, DotToken> Edge { get; private init; } = new(StringComparer.OrdinalIgnoreCase);

    public DotScope Copy() => new()
    {
        Node = new Dictionary<string, DotToken>(Node, StringComparer.OrdinalIgnoreCase),
        Edge = new Dictionary<string, DotToken>(Edge, StringComparer.OrdinalIgnoreCase)
    };
}
