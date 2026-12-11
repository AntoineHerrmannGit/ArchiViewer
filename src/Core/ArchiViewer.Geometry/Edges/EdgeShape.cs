using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Résultat du calcul d’un lien, prêt à dessiner.</summary>
/// <param name="Figure">Tracé du trait, de la source à la cible.</param>
/// <param name="LabelAnchor">Point d’ancrage du libellé, avant décalages.</param>
/// <param name="LabelTangent">Tangente unitaire au point d’ancrage (sert aussi au déplacement du libellé).</param>
/// <param name="LabelCenter">Centre du libellé, décalages appliqués.</param>
/// <param name="StartArrow">Flèche de départ (visible seulement pour un lien double).</param>
/// <param name="IsStartArrowVisible">Vrai si la flèche de départ doit être dessinée.</param>
/// <param name="EndArrow">Flèche d’arrivée.</param>
/// <param name="IsEndArrowVisible">Vrai si la flèche d’arrivée doit être dessinée.</param>
/// <param name="EditHandles">Poignées d’édition du tracé (Manhattan et spline ; aucune pour un lien droit).</param>
/// <param name="EndOffsets">Décalages des points visés qui ont servi au calcul (écartement des liens).</param>
public sealed record EdgeShape(
    PathFigure2D Figure,
    Point2D LabelAnchor,
    Vector2D LabelTangent,
    Point2D LabelCenter,
    ArrowHead StartArrow,
    bool IsStartArrowVisible,
    ArrowHead EndArrow,
    bool IsEndArrowVisible,
    IReadOnlyList<EdgeEditHandle> EditHandles,
    EdgeEndOffsets EndOffsets = default);
