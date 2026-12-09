using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Courbe de Bézier quadratique.</summary>
public sealed record QuadraticBezierSegment2D(Point2D Control, Point2D End) : PathSegment2D(End);
