namespace ArchiViewer.Geometry.Edges;

/// <summary>Formes des liens telles qu’elles sont dessinées, et ce que le dessin a décidé pour elles.</summary>
/// <param name="Shapes">Forme de chaque lien, dans l’ordre donné (null : tracé impossible).</param>
/// <param name="Memory">Ordre des extrémités écartées et chemins choisis, à figer pendant un geste.</param>
public sealed record EdgeArrangement(IReadOnlyList<EdgeShape?> Shapes, EdgeLayoutMemory Memory);
