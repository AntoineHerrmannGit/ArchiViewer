using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Calcule la forme complète d’un lien.</summary>
public interface IEdgeShapeBuilder
{
    /// <param name="edge">Lien à calculer.</param>
    /// <param name="source">Forme source.</param>
    /// <param name="targets">Formes cibles, dans l’ordre du lien (au moins une).</param>
    EdgeShape Build(DiagramEdge edge, DiagramNode source, IReadOnlyList<DiagramNode> targets);

    /// <summary>Réglage du tracé d’un lien à cible unique quand sa poignée est déplacée, ou null.</summary>
    EdgeRouteAdjustment? DragEditHandle(DiagramEdge edge, DiagramNode source, DiagramNode target, Point2D point);
}
