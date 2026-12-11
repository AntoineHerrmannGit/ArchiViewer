using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Lien à cible unique : départ et arrivée du tracé complet (centres des formes, ou départs à angle droit vers les
/// points de passage), avant la découpe aux contours.
/// </summary>
public sealed record SingleTargetRoute(
    DiagramEdge Edge, DiagramNode Source, DiagramNode Target, Point2D Start, Point2D End);
