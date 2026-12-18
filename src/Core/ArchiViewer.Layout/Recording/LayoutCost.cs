namespace ArchiViewer.Layout.Recording;

/// <summary>
/// Note d’une disposition enregistrée, telle que le moteur la juge : les fautes graves d’abord (liens superposés,
/// chevauchements, puis liens sous une forme), puis, à fautes égales, le coût pondéré.
/// </summary>
/// <param name="Overlaps">Chevauchements (formes entre elles, ou libellé de lien et forme).</param>
/// <param name="EdgesThroughShapes">Liens qui passent sous une forme (paires lien-forme).</param>
/// <param name="Crossings">Croisements de liens.</param>
/// <param name="Weighted">
/// Coût qui départage deux dispositions aux fautes égales, propre au moteur (physique : coût pondéré ; arbre :
/// croisements). Plus il est bas, meilleure est la disposition.
/// </param>
/// <param name="Superposed">Paires de liens superposés (0 si le moteur ne le mesure pas).</param>
public sealed record LayoutCost(int Overlaps, int EdgesThroughShapes, int Crossings, double Weighted, int Superposed = 0)
{
    /// <summary>Fautes graves : liens superposés, chevauchements et liens sous une forme.</summary>
    public int SeriousFaults => Superposed + Overlaps + EdgesThroughShapes;
}
