using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Courbe de Bézier cubique.</summary>
public sealed record CubicBezierSegment2D(Point2D Control1, Point2D Control2, Point2D End) : PathSegment2D(End);
