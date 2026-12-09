using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Calcule la forme complète d’un lien.</summary>
public interface IEdgeShapeBuilder
{
    /// <param name="edge">Lien à calculer.</param>
    /// <param name="source">Forme source.</param>
    /// <param name="target">Forme cible.</param>
    EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target);

    /// <summary>Réglage du tracé d’un lien à cible unique quand sa poignée est déplacée, ou null.</summary>
    EdgeRouteAdjustment? DragEditHandle(DiagramEdge edge, DiagramNode source, DiagramNode target, Point2D point);
}
