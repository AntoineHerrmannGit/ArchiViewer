namespace ArchiViewer.Layout.Layered.Model;

/// <summary>
/// Sommet du graphe en étages : une forme, ou un point de passage d’un lien qui franchit un étage (largeur nulle).
/// </summary>
/// <param name="NodeId">Forme représentée, ou null pour un point de passage.</param>
/// <param name="Rank">Rang de l’étage, 0 en haut.</param>
/// <param name="Width">Largeur de la forme (0 pour un point de passage).</param>
/// <param name="Height">Hauteur de la forme (0 pour un point de passage).</param>
/// <param name="Order">Rang de la forme dans le document (départage stable).</param>
internal sealed record LayeredVertex(Guid? NodeId, int Rank, double Width, double Height, int Order)
{
    public bool IsDummy => NodeId is null;
}
