namespace ArchiViewer.Layout;

/// <summary>Défauts d’une disposition, dans l’ordre où les moteurs les éliminent.</summary>
/// <param name="Overlaps">Chevauchements (formes entre elles, ou libellé de lien et forme).</param>
/// <param name="EdgesThroughShapes">Liens qui passent sous une forme (paires lien-forme).</param>
/// <param name="Crossings">Croisements de liens.</param>
/// <param name="Superposed">Paires de liens superposés (l’un court sur l’autre), éliminées avant tout (0 si le moteur ne
/// le mesure pas).</param>
public sealed record LayoutFaults(int Overlaps, int EdgesThroughShapes, int Crossings, int Superposed = 0)
{
    /// <summary>Vrai si cette disposition a moins de défauts, comparés dans l’ordre de priorité.</summary>
    public bool IsBetterThan(LayoutFaults other) =>
        Superposed != other.Superposed ? Superposed < other.Superposed
        : Overlaps != other.Overlaps ? Overlaps < other.Overlaps
        : EdgesThroughShapes != other.EdgesThroughShapes ? EdgesThroughShapes < other.EdgesThroughShapes
        : Crossings < other.Crossings;
}
