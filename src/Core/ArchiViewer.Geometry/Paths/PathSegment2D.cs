using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Segment d’un tracé ; il part du point d’arrivée du segment précédent.</summary>
public abstract record PathSegment2D(Point2D End);
