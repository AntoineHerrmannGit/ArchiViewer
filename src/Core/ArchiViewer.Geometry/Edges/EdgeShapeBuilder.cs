using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Calcul des liens : extrémités, tracé, flèches, libellé et poignée, délégués au tracé du lien.</summary>
public sealed class EdgeShapeBuilder(IEdgeRouterCatalog routers) : IEdgeShapeBuilder
{
    public EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target)
    {
        ArgumentNullException.ThrowIfNull(edge);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        return BuildShape(routers.Get(edge.Routing), edge, source, target);
    }

    public EdgeRouteAdjustment? DragEditHandle(DiagramEdge edge, DiagramNode source, DiagramNode target, Point2D point) =>
        routers.Get(edge.Routing).DragEditHandle(CreateRoute(edge, source, target), point);

    private static SingleTargetRoute CreateRoute(DiagramEdge edge, DiagramNode source, DiagramNode target)
    {
        if (edge.HasWaypoints)
        {
            var first = edge.Waypoints[0];
            var last = edge.Waypoints[^1];
            return new(edge, source, target,
                NodeGeometry.GetOrthogonalAttachment(source, new Point2D(first.X, first.Y)),
                NodeGeometry.GetOrthogonalAttachment(target, new Point2D(last.X, last.Y)));
        }

        return new(edge, source, target,
            NodeGeometry.GetConnectionPoint(source, target),
            NodeGeometry.GetConnectionPoint(target, source));
    }

    private static EdgeShape BuildShape(IEdgeRouter router, DiagramEdge edge, DiagramNode source, DiagramNode target)
    {
        var route = CreateRoute(edge, source, target);
        var figure = new PathFigure2D(route.Start, router.BuildSegments(route));
        var (anchor, tangent) = router.GetLabelAnchor(route);
        var (first, last) = router.GetArrowTangentPoints(route);
        var isStroked = edge.StrokeStyle != LineStyle.Transparent;
        return new EdgeShape(
            figure,
            anchor,
            tangent,
            EdgeLabelPlacement.GetCenter(anchor, tangent, edge.LabelOffsetAlong, edge.LabelOffsetPerpendicular),
            ArrowHead.Create(route.Start, first),
            isStroked && edge.Direction == EdgeDirection.Both,
            ArrowHead.Create(route.End, last),
            isStroked && edge.Direction is EdgeDirection.Forward or EdgeDirection.Both,
            router.GetEditHandle(route));
    }
}
