namespace ArchiViewer.Layout.Layered.Placement;

/// <summary>Placement horizontal calculé : centre de chaque sommet et points d’attache de chaque morceau de lien.</summary>
/// <param name="Centers">Abscisse du centre de chaque sommet (forme ou point de passage).</param>
/// <param name="TopPorts">Abscisse d’arrivée de chaque morceau, sur le haut du sommet du dessous.</param>
/// <param name="BottomPorts">Abscisse de départ de chaque morceau, sous le sommet du haut.</param>
internal sealed record LayerPlacement(double[] Centers, double[] TopPorts, double[] BottomPorts);
