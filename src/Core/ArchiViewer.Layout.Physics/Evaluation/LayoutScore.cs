namespace ArchiViewer.Layout.Physics.Evaluation;

/// <summary>
/// Note d’une disposition. Deux fautes sont éliminées en priorité (comparaison dans cet ordre) :
/// les chevauchements (deux formes, ou un libellé de lien et une forme), puis les liens qui passent sous une forme. À égalité, c’est le coût pondéré
/// qui départage : croisements, espacement, groupes, familles et éloignement de la position de départ.
/// </summary>
internal readonly record struct LayoutScore(
    int Overlaps,
    int EdgesThroughShapes,
    int Crossings,
    double Weighted) : IComparable<LayoutScore>
{
    /// <summary>Écart de coût pondéré en dessous duquel deux dispositions sont jugées équivalentes.</summary>
    public const double Tolerance = 1e-6;

    /// <summary>Note publiée dans l’enregistrement d’une optimisation.</summary>
    public ArchiViewer.Layout.Recording.LayoutCost ToCost() => new(Overlaps, EdgesThroughShapes, Crossings, Weighted);

    public int CompareTo(LayoutScore other)
    {
        if (Overlaps != other.Overlaps)
            return Overlaps.CompareTo(other.Overlaps);
        if (EdgesThroughShapes != other.EdgesThroughShapes)
            return EdgesThroughShapes.CompareTo(other.EdgesThroughShapes);
        if (Math.Abs(Weighted - other.Weighted) <= Tolerance)
            return 0;
        return Weighted.CompareTo(other.Weighted);
    }

    public bool IsBetterThan(LayoutScore other) => CompareTo(other) < 0;
}
