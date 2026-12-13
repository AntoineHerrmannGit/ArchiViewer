using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Tracé en courbe qui passe par ses points de passage. Le tracé automatique a un point, au milieu des extrémités :
/// la courbe est droite tant qu’on ne l’a pas déplacé. Avec un point, la courbe est une Bézier cubique qui y passe à
/// mi-parcours ; avec plusieurs, une suite de Bézier (Catmull-Rom). Chaque point a une poignée.
/// </summary>
public sealed class SplineEdgeRouter : IEdgeRouter
{
    public EdgeRouting Routing => EdgeRouting.Spline;

    public IReadOnlyList<Point2D> GetWaypoints(SingleTargetRoute route) =>
        route.Edge.HasWaypoints
            ? route.Edge.Waypoints.Select(point => new Point2D(point.X, point.Y)).ToArray()
            : [new Point2D((route.Start.X + route.End.X) / 2, (route.Start.Y + route.End.Y) / 2)];

    public IReadOnlyList<PathSegment2D> BuildSegments(SingleTargetRoute route)
    {
        var (start, end) = (route.Start, route.End);
        var waypoints = GetWaypoints(route);
        if (waypoints.Count == 1)
        {
            // Bézier qui passe par le point à t = ½ : contrôles au tiers et aux deux tiers, décalés de 4/3 du point.
            var oneThird = (end - start) / 3;
            var offset = (waypoints[0] - new Point2D((start.X + end.X) / 2, (start.Y + end.Y) / 2)) * (4d / 3);
            return [new CubicBezierSegment2D(start + oneThird + offset, start + oneThird * 2 + offset, end)];
        }

        Point2D[] points = [start, .. waypoints, end];
        var segments = new List<PathSegment2D>();
        for (var index = 0; index + 1 < points.Length; index++)
        {
            var previous = points[Math.Max(0, index - 1)];
            var next = points[Math.Min(points.Length - 1, index + 2)];
            segments.Add(new CubicBezierSegment2D(
                points[index] + (points[index + 1] - previous) / 6,
                points[index + 1] - (next - points[index]) / 6,
                points[index + 1]));
        }
        return segments;
    }

    public IReadOnlyList<EdgeEditHandle> GetEditHandles(SingleTargetRoute route) =>
        GetWaypoints(route).Select((point, index) => new EdgeEditHandle(index, point)).ToArray();

    public IReadOnlyList<Point2D>? DragEditHandle(SingleTargetRoute route, int handle, Point2D point)
    {
        var waypoints = GetWaypoints(route).ToArray();
        if (handle < 0 || handle >= waypoints.Length)
            return null;

        waypoints[handle] = point;
        return waypoints;
    }
}
