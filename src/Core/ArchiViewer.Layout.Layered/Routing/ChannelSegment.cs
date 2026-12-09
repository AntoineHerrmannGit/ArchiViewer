namespace ArchiViewer.Layout.Layered.Routing;

/// <summary>Morceau de lien dans l’espace entre deux étages : il descend de <see cref="Top"/> à <see cref="Bottom"/>.</summary>
/// <param name="Segment">Indice du morceau dans le graphe.</param>
/// <param name="Top">Abscisse de départ, sous le sommet du haut.</param>
/// <param name="Bottom">Abscisse d’arrivée, sur le sommet du dessous.</param>
internal sealed record ChannelSegment(int Segment, double Top, double Bottom)
{
    /// <summary>Vrai si le morceau descend tout droit (aucune piste horizontale).</summary>
    public bool IsStraight => Math.Abs(Top - Bottom) < 0.5;

    public bool GoesRight => Bottom > Top;

    public double Left => Math.Min(Top, Bottom);

    public double Right => Math.Max(Top, Bottom);

    /// <summary>Vrai si les pistes horizontales des deux morceaux se recouvriraient à une même hauteur.</summary>
    public bool Overlaps(ChannelSegment other, double clearance) =>
        Math.Max(Left, other.Left) <= Math.Min(Right, other.Right) + clearance;
}
