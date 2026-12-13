namespace ArchiViewer.Domain.Diagrams;

/// <summary>
/// Point d’attache fixé d’une extrémité de lien : un côté de la forme et un rang. Le rang 0 est le milieu du côté ;
/// chaque rang l’écarte de <see cref="Spacing"/> pixels, vers la droite (côtés haut et bas) ou vers le bas (côtés gauche
/// et droit) s’il est positif. Un rang qui ne tient plus sur le côté (forme rétrécie) est ramené au dernier qui tient.
/// </summary>
/// <param name="Side">Côté de la forme.</param>
/// <param name="Slot">Rang depuis le milieu du côté.</param>
public readonly record struct EdgeAnchor(NodeSide Side, int Slot)
{
    /// <summary>Écart entre deux points d’attache voisins d’un côté.</summary>
    public const double Spacing = 32;

    /// <summary>Rang le plus éloigné du milieu accepté dans un fichier.</summary>
    public const int MaximumSlot = 1000;
}
