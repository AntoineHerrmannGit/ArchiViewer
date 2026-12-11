using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Tracé de recherche de l’optimiseur : le calcul d’avant le contour réel. Les extrémités sont sur le rectangle
/// englobant, dans la direction de l’autre centre (<see cref="BoundingBoxAttachment"/>), sans découpe ni écartement.
/// Un tracé Manhattan suit ainsi de près la droite entre les centres, sur laquelle raisonnent les heuristiques de
/// l’optimiseur (ressorts, relocalisations) : la recherche y trouve de bien meilleures dispositions qu’avec le tracé
/// dessiné, qui ne sert qu’à affiner à la fin.
/// </summary>
public sealed class SearchEdgeShapeBuilder(IEdgeRouterCatalog routers) : IEdgeShapeBuilder
{
    public IEdgeShapeBuilder SearchShapes => this;

    public EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target) =>
        Build(edge, source, target, EdgeEndOffsets.None);

    /// <summary>Les décalages sont ignorés : le tracé de recherche n’écarte pas les liens.</summary>
    public EdgeShape Build(DiagramEdge edge, DiagramNode source, DiagramNode target, EdgeEndOffsets offsets)
    {
        ArgumentNullException.ThrowIfNull(edge);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        var router = routers.Get(edge.Routing);
        var route = CreateRoute(edge, source, target);
        return EdgeShapeAssembler.Assemble(
            router, route, new PathFigure2D(route.Start, router.BuildSegments(route)), EdgeEndOffsets.None);
    }

    public IReadOnlyList<EdgeShape?> BuildAll(IReadOnlyList<EdgeLink> links)
    {
        ArgumentNullException.ThrowIfNull(links);
        var shapes = new EdgeShape?[links.Count];
        for (var index = 0; index < links.Count; index++)
        {
            try
            {
                shapes[index] = Build(links[index].Edge, links[index].Source, links[index].Target);
            }
            catch (ArgumentException)
            {
                shapes[index] = null;
            }
        }
        return shapes;
    }

    public EdgeRouteAdjustment? DragEditHandle(
        DiagramEdge edge, DiagramNode source, DiagramNode target, Point2D point, EdgeEndOffsets offsets = default) =>
        routers.Get(edge.Routing).DragEditHandle(CreateRoute(edge, source, target), point);

    private static SingleTargetRoute CreateRoute(DiagramEdge edge, DiagramNode source, DiagramNode target)
    {
        if (edge.HasWaypoints)
        {
            var first = edge.Waypoints[0];
            var last = edge.Waypoints[^1];
            return new(edge, source, target,
                BoundingBoxAttachment.GetOrthogonalAttachment(source, new Point2D(first.X, first.Y)),
                BoundingBoxAttachment.GetOrthogonalAttachment(target, new Point2D(last.X, last.Y)));
        }

        return new(edge, source, target,
            BoundingBoxAttachment.GetConnectionPoint(source, NodeGeometry.GetCenter(target)),
            BoundingBoxAttachment.GetConnectionPoint(target, NodeGeometry.GetCenter(source)));
    }
}
