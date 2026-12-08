using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Tracé en ligne droite.</summary>
public sealed class StraightEdgeRouter : IEdgeRouter
{
    public EdgeRouting Routing => EdgeRouting.Straight;

    public IReadOnlyList<PathSegment2D> BuildSegments(SingleTargetRoute route) => [new LineSegment2D(route.End)];

    public (Point2D Position, Vector2D Tangent) GetLabelAnchor(SingleTargetRoute route) =>
        PolylineMath.GetMidpoint([route.Start, route.End]);

    public (Point2D First, Point2D Last) GetArrowTangentPoints(SingleTargetRoute route) =>
        GetMidpointTangentPoints(route.Start, route.End);

    public IReadOnlyList<PathSegment2D> BuildBranchSegments(BranchRoute branch) => [new LineSegment2D(branch.End)];

    public (Point2D First, Point2D Last) GetBranchArrowTangentPoints(BranchRoute branch) =>
        GetMidpointTangentPoints(branch.Start, branch.End);

    public Vector2D GetBranchTangentAtEnd(BranchRoute branch) => branch.End - branch.Start;

    public Point2D? GetEditHandle(SingleTargetRoute route) => null;

    public EdgeRouteAdjustment? DragEditHandle(SingleTargetRoute route, Point2D point) => null;

    private static (Point2D First, Point2D Last) GetMidpointTangentPoints(Point2D start, Point2D end)
    {
        var midpoint = new Point2D((start.X + end.X) / 2, (start.Y + end.Y) / 2);
        return (midpoint != start ? midpoint : end, midpoint != end ? midpoint : start);
    }
}
