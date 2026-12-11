using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Tracé en ligne droite.</summary>
public sealed class StraightEdgeRouter : IEdgeRouter
{
    public EdgeRouting Routing => EdgeRouting.Straight;

    public IReadOnlyList<PathSegment2D> BuildSegments(SingleTargetRoute route) => [new LineSegment2D(route.End)];

    public Point2D? GetEditHandle(SingleTargetRoute route) => null;

    public EdgeRouteAdjustment? DragEditHandle(SingleTargetRoute route, Point2D point) => null;
}
