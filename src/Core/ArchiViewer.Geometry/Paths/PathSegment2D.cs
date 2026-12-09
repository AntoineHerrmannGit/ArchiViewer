using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Segment d’un tracé ; il part du point d’arrivée du segment précédent.</summary>
public abstract record PathSegment2D(Point2D End);

/// <summary>Segment droit.</summary>
public sealed record LineSegment2D(Point2D End) : PathSegment2D(End);

/// <summary>Courbe de Bézier cubique.</summary>
public sealed record CubicBezierSegment2D(Point2D Control1, Point2D Control2, Point2D End) : PathSegment2D(End);

/// <summary>Courbe de Bézier quadratique.</summary>
public sealed record QuadraticBezierSegment2D(Point2D Control, Point2D End) : PathSegment2D(End);
