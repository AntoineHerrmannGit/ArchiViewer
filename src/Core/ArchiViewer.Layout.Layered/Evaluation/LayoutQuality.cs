using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Layout.Layered.Evaluation;

/// <summary>
/// Mesure exacte d’une disposition, sur les tracés tels qu’ils sont dessinés : paires de liens qui se croisent (hors
/// des formes qu’ils partagent), paires de formes qui se chevauchent, paires lien-forme où le lien entre dans une
/// forme qui n’est pas une de ses extrémités.
/// </summary>
internal static class LayoutQuality
{
    private const double ShapeInset = 2;
    private const double SharedEndTolerance = 8;

    public static QualityMeasure Measure(DiagramDocument document, IEdgeShapeBuilder edgeShapes)
    {
        var nodes = document.Nodes.ToDictionary(node => node.Id);
        var rects = document.Nodes.ToDictionary(node => node.Id, NodeGeometry.GetBounds);

        var overlaps = 0;
        for (var first = 0; first < document.Nodes.Count; first++)
        {
            for (var second = first + 1; second < document.Nodes.Count; second++)
            {
                if (Geometry2D.Gap(rects[document.Nodes[first].Id], rects[document.Nodes[second].Id]) < 0)
                    overlaps++;
            }
        }

        var measured = document.Edges
            .Where(edge => nodes.ContainsKey(edge.SourceId) && nodes.ContainsKey(edge.TargetId))
            .Select(edge => new EdgeLink(edge, nodes[edge.SourceId], nodes[edge.TargetId]))
            .ToList();
        // Tracés tels qu’ils sont dessinés ; un tracé impossible (forme de taille nulle) n’est pas mesuré.
        var shapes = edgeShapes.Arrange(measured, null, document.Nodes).Shapes;
        var links = new List<(DiagramEdge Edge, List<Point2D> Points)>();
        for (var index = 0; index < measured.Count; index++)
        {
            if (shapes[index] is { } shape)
                links.Add((measured[index].Edge, PathFlattening.Flatten(shape.Figure)));
        }

        var throughShapes = 0;
        foreach (var (edge, points) in links)
        {
            foreach (var node in document.Nodes)
            {
                if (node.Id == edge.SourceId || node.Id == edge.TargetId)
                    continue;
                if (Enumerable.Range(1, points.Count - 1).Any(index =>
                        Geometry2D.SegmentEntersShape(points[index - 1], points[index], rects[node.Id], node.Shape, ShapeInset)))
                    throughShapes++;
            }
        }

        var crossings = 0;
        for (var first = 0; first < links.Count; first++)
        {
            for (var second = first + 1; second < links.Count; second++)
            {
                var shared = new[] { links[first].Edge.SourceId, links[first].Edge.TargetId }
                    .Intersect([links[second].Edge.SourceId, links[second].Edge.TargetId])
                    .Select(id => rects[id]).ToArray();
                if (Cross(links[first].Points, links[second].Points, shared))
                    crossings++;
            }
        }
        return new QualityMeasure(crossings, overlaps, throughShapes);
    }

    private static bool Cross(List<Point2D> a, List<Point2D> b, Rect2D[] sharedEnds)
    {
        for (var i = 1; i < a.Count; i++)
        {
            for (var j = 1; j < b.Count; j++)
            {
                if (Geometry2D.SegmentsCross(a[i - 1], a[i], b[j - 1], b[j], out var crossing) &&
                    !sharedEnds.Any(rect => Geometry2D.Contains(rect, crossing, SharedEndTolerance)))
                    return true;
            }
        }
        return false;
    }
}
