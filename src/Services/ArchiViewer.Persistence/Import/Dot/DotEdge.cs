namespace ArchiViewer.Persistence.Import.Dot;

/// <summary>Arête DOT entre deux nœuds, avec ses attributs.</summary>
public sealed record DotEdge(string From, string To, Dictionary<string, DotToken> Attributes);
