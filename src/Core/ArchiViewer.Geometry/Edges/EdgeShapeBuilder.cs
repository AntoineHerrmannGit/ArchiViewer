using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Tracé dessiné des liens. Le tracé (délégué au tracé du lien) va d’un centre à l’autre, ou part à angle droit vers
/// les points de passage ; il est ensuite découpé au contour réel des deux formes (<see cref="EdgeClipping"/>).
/// Flèches et libellé suivent le tracé découpé ; les poignées d’édition viennent du tracé. Les points
/// visés peuvent être décalés pour écarter les liens qui arriveraient au même endroit (<see cref="EdgeEndSpreading"/>).
/// </summary>
public sealed class EdgeShapeBuilder(IEdgeRouterCatalog routers) : IEdgeShapeBuilder
{
    private readonly SearchEdgeShapeBuilder _search = new(routers);

    public IEdgeShapeBuilder SearchShapes => _search;

    public EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target) =>
        Build(edge, source, target, EdgeEndOffsets.None);

    public EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets)
    {
        ArgumentNullException.ThrowIfNull(edge);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        var router = routers.Get(edge.Routing);
        var route = CreateRoute(edge, source, target, offsets);
        var figure = EdgeClipping.Clip(new PathFigure2D(route.Start, router.BuildSegments(route)), source, target);
        return EdgeShapeAssembler.Assemble(route, figure, router.GetEditHandles(route), offsets);
    }

    public IReadOnlyList<EdgeShape?> BuildAll(IReadOnlyList<EdgeLink> links) => EdgeEndSpreading.BuildAll(this, links);

    public IReadOnlyList<Point2D>? DragEditHandle(
        DiagramEdge edge, DiagramNode source, DiagramNode target, int handle, Point2D point, EdgeEndOffsets offsets = default) =>
        routers.Get(edge.Routing).DragEditHandle(CreateRoute(edge, source, target, offsets), handle, point);

    private static SingleTargetRoute CreateRoute(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets)
    {
        // Un tracé Manhattan réglé part à angle droit vers ses coins ; les autres visent le centre des formes.
        if (edge.HasWaypoints && edge.Routing == EdgeRouting.Manhattan)
        {
            var first = edge.Waypoints[0];
            var last = edge.Waypoints[^1];
            return new(edge, source, target,
                NodeGeometry.GetInnerAttachment(source, new Point2D(first.X, first.Y)) + offsets.Source,
                NodeGeometry.GetInnerAttachment(target, new Point2D(last.X, last.Y)) + offsets.Target);
        }

        return new(edge, source, target,
            NodeGeometry.GetCenter(source) + offsets.Source,
            NodeGeometry.GetCenter(target) + offsets.Target);
    }
}
