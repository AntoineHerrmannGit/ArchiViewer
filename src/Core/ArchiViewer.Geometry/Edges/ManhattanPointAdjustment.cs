using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Point milieu d’un tracé Manhattan : passe le lien à deux coudes.</summary>
public sealed record ManhattanPointAdjustment(double OffsetX, double OffsetY) : EdgeRouteAdjustment
{
    public override void ApplyTo(DiagramEdge edge)
    {
        edge.ManhattanBendCount = 2;
        edge.ManhattanPointOffsetX = OffsetX;
        edge.ManhattanPointOffsetY = OffsetY;
    }
}
