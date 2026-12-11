using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Tracé en ligne droite, sans point de passage ni poignée.</summary>
public sealed class StraightEdgeRouter : IEdgeRouter
{
    public EdgeRouting Routing => EdgeRouting.Straight;

    public IReadOnlyList<Point2D> GetWaypoints(SingleTargetRoute route) => [];

    public IReadOnlyList<PathSegment2D> BuildSegments(SingleTargetRoute route) => [new LineSegment2D(route.End)];

    public IReadOnlyList<EdgeEditHandle> GetEditHandles(SingleTargetRoute route) => [];

    public IReadOnlyList<Point2D>? DragEditHandle(SingleTargetRoute route, int handle, Point2D point) => null;
}
