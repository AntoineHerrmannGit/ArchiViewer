namespace ArchiViewer.Persistence.Import.Dot;

/// <summary>Nœud DOT : identifiant, attributs (ceux par défaut au moment de sa création, puis les siens), groupe.</summary>
public sealed class DotNode(string id, Dictionary<string, DotToken> attributes)
{
    public string Id { get; } = id;

    public Dictionary<string, DotToken> Attributes { get; } = attributes;

    /// <summary>Sous-graphe « cluster » le plus intérieur qui le contient, ou null.</summary>
    public string? Cluster { get; set; }
}
