using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Calcul des liens : extrémités, tracé, flèches, libellé et poignée, délégués au tracé du lien.</summary>
public sealed class EdgeShapeBuilder(IEdgeRouterCatalog routers) : IEdgeShapeBuilder
{
    public EdgeShape Build(DiagramEdge edge, DiagramNode source, IReadOnlyList<DiagramNode> targets)
    {
        ArgumentNullException.ThrowIfNull(edge);
        ArgumentNullException.ThrowIfNull(source);
        if (targets.Count == 0)
            throw new ArgumentException("Un lien doit avoir au moins une cible.", nameof(targets));

        var router = routers.Get(edge.Routing);
        return targets.Count > 1
            ? BuildMultiTarget(router, edge, source, targets)
            : BuildSingleTarget(router, edge, source, targets[0]);
    }

    public EdgeRouteAdjustment? DragEditHandle(DiagramEdge edge, DiagramNode source, DiagramNode target, Point2D point) =>
        routers.Get(edge.Routing).DragEditHandle(CreateRoute(edge, source, target), point);

    private static SingleTargetRoute CreateRoute(DiagramEdge edge, DiagramNode source, DiagramNode target) =>
        new(edge, source, target,
            NodeGeometry.GetConnectionPoint(source, target),
            NodeGeometry.GetConnectionPoint(target, source));

    private static EdgeShape BuildSingleTarget(IEdgeRouter router, DiagramEdge edge, DiagramNode source, DiagramNode target)
    {
        var route = CreateRoute(edge, source, target);
        var figure = new PathFigure2D(route.Start, router.BuildSegments(route));
        var (anchor, tangent) = router.GetLabelAnchor(route);
        var (first, last) = router.GetArrowTangentPoints(route);
        return CreateShape(
            edge, [figure], anchor, tangent,
            ArrowHead.Create(route.Start, first),
            [ArrowHead.Create(route.End, last)],
            router.GetEditHandle(route));
    }

    private static EdgeShape BuildMultiTarget(
        IEdgeRouter router, DiagramEdge edge, DiagramNode source, IReadOnlyList<DiagramNode> targets)
    {
        var junction = MultiTargetGeometry.GetJunction(source, targets);
        var trunk = new BranchRoute(edge, NodeGeometry.GetConnectionPoint(source, junction), junction, 0);
        var figures = new List<PathFigure2D> { new(trunk.Start, router.BuildBranchSegments(trunk)) };
        var endArrows = new List<ArrowHead>(targets.Count);
        for (var index = 0; index < targets.Count; index++)
        {
            var branch = new BranchRoute(edge, junction, NodeGeometry.GetConnectionPoint(targets[index], junction), index + 1);
            figures.Add(new PathFigure2D(branch.Start, router.BuildBranchSegments(branch)));
            endArrows.Add(ArrowHead.Create(branch.End, router.GetBranchArrowTangentPoints(branch).Last));
        }

        var tangent = router.GetBranchTangentAtEnd(trunk);
        if (tangent.LengthSquared < 0.001)
            tangent = Vector2D.UnitX;

        return CreateShape(
            edge, figures, junction, tangent.Normalized(),
            ArrowHead.Create(trunk.Start, router.GetBranchArrowTangentPoints(trunk).First),
            endArrows,
            editHandle: null);
    }

    private static EdgeShape CreateShape(
        DiagramEdge edge,
        IReadOnlyList<PathFigure2D> figures,
        Point2D anchor,
        Vector2D tangent,
        ArrowHead startArrow,
        IReadOnlyList<ArrowHead> endArrows,
        Point2D? editHandle)
    {
        var isStroked = edge.StrokeStyle != LineStyle.Transparent;
        return new EdgeShape(
            figures,
            anchor,
            tangent,
            EdgeLabelPlacement.GetCenter(anchor, tangent, edge.LabelOffsetAlong, edge.LabelOffsetPerpendicular),
            startArrow,
            isStroked && edge.Direction == EdgeDirection.Both,
            endArrows,
            isStroked && edge.Direction is EdgeDirection.Forward or EdgeDirection.Both,
            editHandle);
    }
}
