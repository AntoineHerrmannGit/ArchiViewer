namespace ArchiViewer.Editing.Layers;

/// <summary>Élément de l’empilement des plans : une forme ou un lien.</summary>
public readonly record struct LayerEntry(Guid Id, bool IsEdge, int LayerOrder)
{
    public static LayerEntry Node(Guid id) => new(id, false, 0);
    public static LayerEntry Edge(Guid id) => new(id, true, 0);

    /// <summary>Clé d’identité (le plan n’en fait pas partie).</summary>
    public (bool IsEdge, Guid Id) Key => (IsEdge, Id);
}
