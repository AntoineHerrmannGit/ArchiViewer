using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Placement du libellé d’un lien selon la tangente et la perpendiculaire au point d’ancrage.</summary>
public static class EdgeLabelPlacement
{
    /// <summary>Centre du libellé : ancrage + tangente × décalage longitudinal + perpendiculaire × décalage latéral.</summary>
    public static Point2D GetCenter(Point2D anchor, Vector2D tangent, double offsetAlong, double offsetPerpendicular) =>
        anchor + tangent * offsetAlong + tangent.Perpendicular() * offsetPerpendicular;

    /// <summary>
    /// Nouveaux décalages après un glissement de <paramref name="delta"/> depuis les décalages de départ,
    /// bornés à ±48 le long du lien et ±24 perpendiculairement.
    /// </summary>
    public static (double Along, double Perpendicular) GetDraggedOffsets(
        Vector2D tangent, double startAlong, double startPerpendicular, Vector2D delta)
    {
        var along = Math.Clamp(
            startAlong + Vector2D.Dot(delta, tangent),
            -DiagramEdge.MaximumLabelAlongOffset,
            DiagramEdge.MaximumLabelAlongOffset);
        var perpendicular = Math.Clamp(
            startPerpendicular + Vector2D.Dot(delta, tangent.Perpendicular()),
            -DiagramEdge.MaximumLabelPerpendicularOffset,
            DiagramEdge.MaximumLabelPerpendicularOffset);
        return (along, perpendicular);
    }
}
