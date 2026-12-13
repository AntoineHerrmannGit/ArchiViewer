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
        var links = new List<(DiagramEdge Edge, List<Point2D> Points, Rect2D Box)>();
        for (var index = 0; index < measured.Count; index++)
        {
            if (shapes[index] is { } shape)
            {
                var points = PathFlattening.Flatten(shape.Figure);
                links.Add((measured[index].Edge, points, PolylineMath.GetBounds(points)!.Value));
            }
        }

        var throughShapes = 0;
        foreach (var (edge, points, box) in links)
        {
            foreach (var node in document.Nodes)
            {
                if (node.Id != edge.SourceId && node.Id != edge.TargetId &&
                    LinkFaults.FirstSegmentInside(points, box, rects[node.Id], node.Shape) >= 0)
                    throughShapes++;
            }
        }

        var crossings = 0;
        Span<Rect2D> shared = stackalloc Rect2D[2];
        for (var first = 0; first < links.Count; first++)
        {
            var (firstEdge, firstPoints, firstBox) = links[first];
            for (var second = first + 1; second < links.Count; second++)
            {
                var (secondEdge, secondPoints, secondBox) = links[second];
                var count = 0;
                if (firstEdge.SourceId == secondEdge.SourceId || firstEdge.SourceId == secondEdge.TargetId)
                    shared[count++] = rects[firstEdge.SourceId];
                if (firstEdge.TargetId != firstEdge.SourceId &&
                    (firstEdge.TargetId == secondEdge.SourceId || firstEdge.TargetId == secondEdge.TargetId))
                    shared[count++] = rects[firstEdge.TargetId];
                if (LinkFaults.Cross(firstPoints, firstBox, secondPoints, secondBox, shared[..count]))
                    crossings++;
            }
        }
        return new QualityMeasure(crossings, overlaps, throughShapes);
    }
}
