namespace ArchiViewer.Editing;

/// <summary>Éléments modifiés par l’éditeur depuis la dernière notification (index et vues à mettre à jour).</summary>
internal sealed class ChangeSet
{
    public bool DocumentReplaced { get; set; }
    public bool LayersChanged { get; set; }
    public HashSet<Guid> Nodes { get; } = [];
    public HashSet<Guid> Edges { get; } = [];
    public bool IsEmpty => !DocumentReplaced && !LayersChanged && Nodes.Count == 0 && Edges.Count == 0;
}
