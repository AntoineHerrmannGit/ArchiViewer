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
/// Avec la mesure des libellés, <see cref="Arrange"/> écarte aussi les libellés qui se recouvriraient
/// (<see cref="EdgeLabelSpreading"/>).
/// </summary>
public sealed class EdgeShapeBuilder(IEdgeRouterCatalog routers, IEdgeLabelMeasurer? labels = null) : IEdgeShapeBuilder
{
    private readonly SearchEdgeShapeBuilder _search = new(routers);

    public IEdgeShapeBuilder SearchShapes => _search;

    public EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target) =>
        Build(edge, source, target, EdgeEndOffsets.None);

    public EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets) =>
        Build(edge, source, target, offsets, withHandles: true);

    /// <summary>
    /// Forme du lien ; sans <paramref name="withHandles"/>, ses poignées d’édition ne sont pas calculées (la moitié du
    /// coût d’un tracé Manhattan) : pour les tracés essayés pendant un arrangement, dont seul le retenu est affiché.
    /// </summary>
    internal EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets, bool withHandles)
    {
        ArgumentNullException.ThrowIfNull(edge);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        var router = routers.Get(edge.Routing);
        var route = CreateRoute(edge, source, target, offsets);
        var figure = EdgeClipping.Clip(new PathFigure2D(route.Start, router.BuildSegments(route)), source, target);
        return EdgeShapeAssembler.Assemble(route, figure, withHandles ? router.GetEditHandles(route) : [], offsets);
    }

    public IReadOnlyList<EdgeShape?> BuildAll(IReadOnlyList<EdgeLink> links) => EdgeEndSpreading.BuildAll(this, links);

    public EdgeArrangement Arrange(IReadOnlyList<EdgeLink> links, EdgeLayoutMemory? frozen = null, IReadOnlyList<DiagramNode>? obstacles = null)
    {
        var arrangement = EdgeEndSpreading.Arrange(this, links, frozen, obstacles);
        if (labels is null)
            return arrangement;
        obstacles ??= links.SelectMany(link => new[] { link.Source, link.Target }).DistinctBy(node => node.Id).ToList();
        return arrangement with { Shapes = EdgeLabelSpreading.Apply(links, arrangement.Shapes, labels, obstacles) };
    }

    public IReadOnlyList<Point2D>? DragEditHandle(
        DiagramEdge edge, DiagramNode source, DiagramNode target, int handle, Point2D point, EdgeEndOffsets offsets = default) =>
        routers.Get(edge.Routing).DragEditHandle(CreateRoute(edge, source, target, offsets), handle, point);

    private static SingleTargetRoute CreateRoute(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets)
    {
        // Un tracé Manhattan part à angle droit vers ses coins ; les autres visent le centre des formes, ou partent
        // exactement de leur point d’attache fixé (déjà sur le contour : la découpe ne le touche pas).
        if (edge.Routing == EdgeRouting.Manhattan)
            return ManhattanEdgeRouter.CreateRoute(edge, source, target, offsets);

        return new(edge, source, target,
            edge.SourceAnchor is { } sourceAnchor ? EdgeAnchorGeometry.Point(source, sourceAnchor) : NodeGeometry.GetCenter(source) + offsets.Source,
            edge.TargetAnchor is { } targetAnchor ? EdgeAnchorGeometry.Point(target, targetAnchor) : NodeGeometry.GetCenter(target) + offsets.Target);
    }
}
