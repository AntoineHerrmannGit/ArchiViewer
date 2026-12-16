namespace ArchiViewer.Layout.Recording;

/// <summary>Piste d’une optimisation : les images clés d’un départ, d’un affinage ou de la finition.</summary>
/// <param name="Id">Identifiant, unique dans l’enregistrement (« depart-3 »).</param>
/// <param name="Name">Nom affiché (« Départ 4 : couches verticales »).</param>
/// <param name="Kind">Rôle de la piste.</param>
/// <param name="ParentId">Piste dont celle-ci reprend la fin, ou null.</param>
/// <param name="Frames">Images clés, dans l’ordre du calcul (au moins une).</param>
/// <param name="Measure">
/// Mesure qui a noté les images, quand le moteur en emploie plusieurs (« tracé de recherche ») ; null sinon. Les notes
/// de deux pistes ne se comparent exactement que si elles ont la même mesure.
/// </param>
public sealed record LayoutTrack(
    string Id,
    string Name,
    LayoutTrackKind Kind,
    string? ParentId,
    IReadOnlyList<LayoutFrame> Frames,
    string? Measure = null);
