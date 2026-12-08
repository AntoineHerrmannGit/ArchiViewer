using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Lien à cible unique : extrémités déjà calculées sur les contours des formes.</summary>
public sealed record SingleTargetRoute(
    DiagramEdge Edge, DiagramNode Source, DiagramNode Target, Point2D Start, Point2D End);

/// <summary>
/// Portion d’un lien multi-cibles : le tronc (index 0, de la source à la jonction)
/// ou une branche (index ≥ 1, de la jonction à une cible).
/// </summary>
public sealed record BranchRoute(DiagramEdge Edge, Point2D Start, Point2D End, int BranchIndex);
