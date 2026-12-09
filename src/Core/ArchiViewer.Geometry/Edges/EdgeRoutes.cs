using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Lien à cible unique : extrémités déjà calculées sur les contours des formes.</summary>
public sealed record SingleTargetRoute(
    DiagramEdge Edge, DiagramNode Source, DiagramNode Target, Point2D Start, Point2D End);
