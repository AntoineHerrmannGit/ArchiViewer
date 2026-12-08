using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Tracé orthogonal à un coude (angle droit) ou à deux coudes (point milieu réglable).</summary>
public sealed class ManhattanEdgeRouter : IEdgeRouter
{
    public EdgeRouting Routing => EdgeRouting.Manhattan;

    /// <summary>Points du tracé, extrémités comprises, sans doublons consécutifs.</summary>
    public static Point2D[] GetRoutePoints(DiagramEdge edge, Point2D start, Point2D end)
    {
        if (edge.ManhattanBendCount == 1)
        {
            var corner = Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y)
                ? new Point2D(end.X, start.Y)
                : new Point2D(start.X, end.Y);
            return start == corner || corner == end
                ? [start, end]
                : [start, corner, end];
        }

        var waypoint = GetWaypoint(edge, start, end);
        var points = new List<Point2D> { start };

        void AddPoint(Point2D point)
        {
            if (points[^1] != point)
                points.Add(point);
        }

        if (Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y))
        {
            AddPoint(new Point2D(start.X, waypoint.Y));
            AddPoint(new Point2D(end.X, waypoint.Y));
        }
        else
        {
            AddPoint(new Point2D(waypoint.X, start.Y));
            AddPoint(new Point2D(waypoint.X, end.Y));
        }
        AddPoint(end);
        return points.ToArray();
    }

    /// <summary>Point milieu du tracé à deux coudes, décalé perpendiculairement à la direction dominante.</summary>
    public static Point2D GetWaypoint(DiagramEdge edge, Point2D start, Point2D end)
    {
        var midpointX = (start.X + end.X) / 2;
        var midpointY = (start.Y + end.Y) / 2;
        return Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y)
            ? new Point2D(midpointX, midpointY + (edge.ManhattanPointOffsetY ?? 0))
            : new Point2D(midpointX + (edge.ManhattanPointOffsetX ?? 0), midpointY);
    }

    public IReadOnlyList<PathSegment2D> BuildSegments(SingleTargetRoute route) =>
        ToLineSegments(GetRoutePoints(route.Edge, route.Start, route.End));

    public (Point2D Position, Vector2D Tangent) GetLabelAnchor(SingleTargetRoute route) =>
        PolylineMath.GetMidpoint(GetRoutePoints(route.Edge, route.Start, route.End));

    public (Point2D First, Point2D Last) GetArrowTangentPoints(SingleTargetRoute route) =>
        GetTangentPoints(route.Edge, route.Start, route.End);

    public IReadOnlyList<PathSegment2D> BuildBranchSegments(BranchRoute branch) =>
        ToLineSegments(GetRoutePoints(branch.Edge, branch.Start, branch.End));

    public (Point2D First, Point2D Last) GetBranchArrowTangentPoints(BranchRoute branch) =>
        GetTangentPoints(branch.Edge, branch.Start, branch.End);

    public Vector2D GetBranchTangentAtEnd(BranchRoute branch)
    {
        var points = GetRoutePoints(branch.Edge, branch.Start, branch.End);
        var tangent = new Vector2D();
        for (var index = points.Length - 1; index > 0; index--)
        {
            tangent = points[index] - points[index - 1];
            if (tangent.LengthSquared >= 0.001)
                break;
        }
        return tangent;
    }

    public Point2D? GetEditHandle(SingleTargetRoute route)
    {
        var points = GetRoutePoints(route.Edge, route.Start, route.End);
        return route.Edge.ManhattanBendCount == 1 && points.Length > 2
            ? points[1]
            : GetWaypoint(route.Edge, route.Start, route.End);
    }

    public EdgeRouteAdjustment? DragEditHandle(SingleTargetRoute route, Point2D point)
    {
        var (start, end) = (route.Start, route.End);
        return Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y)
            ? new ManhattanPointAdjustment(0, point.Y - (start.Y + end.Y) / 2)
            : new ManhattanPointAdjustment(point.X - (start.X + end.X) / 2, 0);
    }

    private static IReadOnlyList<PathSegment2D> ToLineSegments(Point2D[] points) =>
        points.Skip(1).Select(point => (PathSegment2D)new LineSegment2D(point)).ToArray();

    private static (Point2D First, Point2D Last) GetTangentPoints(DiagramEdge edge, Point2D start, Point2D end)
    {
        var points = GetRoutePoints(edge, start, end);
        var first = end;
        for (var index = 1; index < points.Length; index++)
        {
            if (points[index] == start)
                continue;
            first = points[index];
            break;
        }

        var last = start;
        for (var index = points.Length - 2; index >= 0; index--)
        {
            if (points[index] == end)
                continue;
            last = points[index];
            break;
        }

        return (first, last);
    }
}
