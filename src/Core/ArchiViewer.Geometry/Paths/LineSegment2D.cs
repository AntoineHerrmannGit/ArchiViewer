using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Segment droit.</summary>
public sealed record LineSegment2D(Point2D End) : PathSegment2D(End);
