using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Réglage d’un tracé produit par le déplacement de sa poignée d’édition.</summary>
public abstract record EdgeRouteAdjustment
{
    /// <summary>Reporte le réglage sur le lien.</summary>
    public abstract void ApplyTo(DiagramEdge edge);
}
