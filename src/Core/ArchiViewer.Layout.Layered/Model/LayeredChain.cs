namespace ArchiViewer.Layout.Layered.Model;

/// <summary>Lien du diagramme : ses morceaux, du projet dépendant (en haut) vers sa dépendance (en bas).</summary>
/// <param name="EdgeId">Lien du document.</param>
/// <param name="Segments">Indices des morceaux dans <see cref="LayeredGraph.Segments"/>, de haut en bas.</param>
internal sealed record LayeredChain(Guid EdgeId, IReadOnlyList<int> Segments);
