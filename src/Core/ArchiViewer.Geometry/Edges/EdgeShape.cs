using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Résultat du calcul d’un lien, prêt à dessiner.</summary>
/// <param name="Figures">Figures du trait : une pour un lien simple ; le tronc puis une branche par cible pour un lien multi-cibles.</param>
/// <param name="LabelAnchor">Point d’ancrage du libellé, avant décalages.</param>
/// <param name="LabelTangent">Tangente unitaire au point d’ancrage (sert aussi au déplacement du libellé).</param>
/// <param name="LabelCenter">Centre du libellé, décalages appliqués.</param>
/// <param name="StartArrow">Flèche de départ (visible seulement pour un lien double).</param>
/// <param name="IsStartArrowVisible">Vrai si la flèche de départ doit être dessinée.</param>
/// <param name="EndArrows">Une flèche d’arrivée par cible.</param>
/// <param name="AreEndArrowsVisible">Vrai si les flèches d’arrivée doivent être dessinées.</param>
/// <param name="EditHandle">Poignée d’édition du tracé (liens simples Manhattan et spline), sinon null.</param>
public sealed record EdgeShape(
    IReadOnlyList<PathFigure2D> Figures,
    Point2D LabelAnchor,
    Vector2D LabelTangent,
    Point2D LabelCenter,
    ArrowHead StartArrow,
    bool IsStartArrowVisible,
    IReadOnlyList<ArrowHead> EndArrows,
    bool AreEndArrowsVisible,
    Point2D? EditHandle);
