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
/// dessiné, qui ne sert qu’à affiner à la fin. Le tracé Manhattan automatique y garde l’ancien calcul : un coin, dans
/// la direction dominante.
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
        var route = CreateRoute(edge, source, target);
        var segments = edge.Routing == EdgeRouting.Manhattan && !edge.HasWaypoints
            ? OneCorner(route.Start, route.End)
            : routers.Get(edge.Routing).BuildSegments(route);
        return EdgeShapeAssembler.Assemble(route, new PathFigure2D(route.Start, segments), [], EdgeEndOffsets.None);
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

    /// <summary>Le tracé de recherche n’écarte pas les liens : aucun ordre à mémoriser.</summary>
    public EdgeArrangement Arrange(IReadOnlyList<EdgeLink> links, EdgeLayoutMemory? frozen = null, IReadOnlyList<DiagramNode>? obstacles = null) =>
        new(BuildAll(links), EdgeLayoutMemory.Empty);

    /// <summary>Le tracé de recherche n’a pas de poignée.</summary>
    public IReadOnlyList<Point2D>? DragEditHandle(
        DiagramEdge edge, DiagramNode source, DiagramNode target, int handle, Point2D point, EdgeEndOffsets offsets = default) =>
        null;

    /// <summary>Tracé à un coin, dans la direction dominante.</summary>
    private static IReadOnlyList<PathSegment2D> OneCorner(Point2D start, Point2D end)
    {
        var corner = Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y)
            ? new Point2D(end.X, start.Y)
            : new Point2D(start.X, end.Y);
        return start == corner || corner == end
            ? [new LineSegment2D(end)]
            : [new LineSegment2D(corner), new LineSegment2D(end)];
    }

    private static SingleTargetRoute CreateRoute(DiagramEdge edge, DiagramNode source, DiagramNode target)
    {
        if (edge.HasWaypoints && edge.Routing == EdgeRouting.Manhattan)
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
