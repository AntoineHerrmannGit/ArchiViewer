namespace ArchiViewer.Domain.Diagrams;

/// <summary>Points d’attache des deux extrémités d’un lien (null : extrémité automatique).</summary>
/// <param name="Source">Point d’attache à la source.</param>
/// <param name="Target">Point d’attache à la cible.</param>
public readonly record struct EdgeAnchorPair(EdgeAnchor? Source, EdgeAnchor? Target);
