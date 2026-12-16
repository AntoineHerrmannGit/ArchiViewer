using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Layered.Evaluation;

namespace ArchiViewer.Layout.Layered.Recording;

/// <summary>Disposition tracée, gardée pour l’enregistrement d’une optimisation.</summary>
/// <param name="Stage">Étape du calcul.</param>
/// <param name="Positions">Coin supérieur gauche des formes.</param>
/// <param name="Routes">Points de passage des liens.</param>
/// <param name="Quality">Qualité mesurée sur le tracé final.</param>
internal sealed record RoutedLayout(
    string Stage,
    IReadOnlyDictionary<Guid, Point2D> Positions,
    IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>> Routes,
    QualityMeasure Quality);
