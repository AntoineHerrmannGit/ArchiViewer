namespace ArchiViewer.Layout.Layered.Model;

/// <summary>Morceau d’un lien entre deux étages voisins : du sommet du haut vers celui du dessous.</summary>
/// <param name="Upper">Sommet de l’étage du haut.</param>
/// <param name="Lower">Sommet de l’étage du dessous.</param>
/// <param name="Chain">Indice du lien dans <see cref="LayeredGraph.Chains"/>.</param>
internal sealed record LayerSegment(int Upper, int Lower, int Chain);
