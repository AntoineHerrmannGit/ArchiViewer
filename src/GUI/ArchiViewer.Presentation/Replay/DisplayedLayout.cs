using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Presentation.Replay;

/// <summary>Disposition affichée par la relecture à un instant donné.</summary>
/// <param name="Positions">Coin supérieur gauche de chaque forme, en coordonnées positives.</param>
/// <param name="Routes">
/// Points de passage des liens de l’image, ou null : tracé automatique (pendant un glissement entre deux images, et pour
/// les moteurs qui ne tracent pas les liens).
/// </param>
public sealed record DisplayedLayout(
    IReadOnlyDictionary<Guid, Point2D> Positions,
    IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>>? Routes);
