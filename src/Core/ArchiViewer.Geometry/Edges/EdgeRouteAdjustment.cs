using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Réglage d’un tracé produit par le déplacement de sa poignée d’édition.</summary>
public abstract record EdgeRouteAdjustment
{
    /// <summary>Reporte le réglage sur le lien.</summary>
    public abstract void ApplyTo(DiagramEdge edge);
}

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

/// <summary>Point milieu d’une spline : remplace les anciens points de contrôle.</summary>
public sealed record SplinePointAdjustment(double OffsetX, double OffsetY) : EdgeRouteAdjustment
{
    public override void ApplyTo(DiagramEdge edge)
    {
        edge.SplinePointOffsetX = OffsetX;
        edge.SplinePointOffsetY = OffsetY;
        edge.Control1OffsetX = null;
        edge.Control1OffsetY = null;
        edge.Control2OffsetX = null;
        edge.Control2OffsetY = null;
    }
}
