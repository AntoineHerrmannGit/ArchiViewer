namespace ArchiViewer.Geometry.Edges;

/// <summary>Une extrémité de lien, repérée par son lien et son côté (départ ou arrivée).</summary>
/// <param name="EdgeId">Identifiant du lien.</param>
/// <param name="IsSource">Vrai pour l’extrémité de départ.</param>
public readonly record struct EdgeEndKey(Guid EdgeId, bool IsSource);
