namespace ArchiViewer.Editing.Changes;

/// <summary>
/// Description d’une modification. Pour chaque identifiant cité, l’élément a été ajouté,
/// modifié ou supprimé : il suffit de comparer avec le document pour le savoir.
/// </summary>
public sealed class DiagramChangedEventArgs(
    bool documentReplaced,
    IReadOnlySet<Guid> nodeIds,
    IReadOnlySet<Guid> edgeIds,
    bool layersChanged) : EventArgs
{
    /// <summary>Le document entier a été remplacé (nouveau, ouverture, annuler, rétablir) : tout redessiner.</summary>
    public bool DocumentReplaced { get; } = documentReplaced;

    /// <summary>Formes ajoutées, modifiées ou supprimées.</summary>
    public IReadOnlySet<Guid> NodeIds { get; } = nodeIds;

    /// <summary>Liens ajoutés, modifiés ou supprimés (dont les liens des formes déplacées).</summary>
    public IReadOnlySet<Guid> EdgeIds { get; } = edgeIds;

    /// <summary>L’empilement des plans a changé.</summary>
    public bool LayersChanged { get; } = layersChanged;
}
