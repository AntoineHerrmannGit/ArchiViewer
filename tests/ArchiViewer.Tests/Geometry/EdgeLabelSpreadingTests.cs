using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics.Evaluation;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Geometry;

/// <summary>Libellés écartés au dessin : deux libellés ne se recouvrent pas.</summary>
public sealed class EdgeLabelSpreadingTests
{
    private static readonly IEdgeShapeBuilder EdgeShapes =
        new ServiceCollection().AddArchiViewerGeometry().BuildServiceProvider().GetRequiredService<IEdgeShapeBuilder>();

    private static DiagramNode Node(double x, double y) => new() { X = x, Y = y, Width = 180, Height = 100 };

    private static Rect2D Frame(EdgeShape shape, string label)
    {
        var size = EstimatedEdgeLabelMeasurer.Instance.Measure(label)!.Value;
        return new Rect2D(shape.LabelCenter.X - size.Width / 2, shape.LabelCenter.Y - size.Height / 2, size.Width, size.Height);
    }

    [Fact]
    public void DeuxLiensVerticauxCoteACote_LibellesEcartesLeLongDuLien()
    {
        // Deux liens entre les mêmes formes, l’un au-dessus de l’autre : leurs milieux sont côte à côte.
        var top = Node(0, 0);
        var bottom = Node(0, 400);
        var first = new DiagramEdge { SourceId = top.Id, TargetId = bottom.Id, Label = "Cache lookup" };
        var second = new DiagramEdge { SourceId = bottom.Id, TargetId = top.Id, Label = "Cache hit / miss" };
        EdgeLink[] links = [new(first, top, bottom), new(second, bottom, top)];

        var shapes = EdgeShapes.Arrange(links, null, [top, bottom]).Shapes;
        var lone = EdgeShapes.Build(first, top, bottom);

        Assert.True(ArchiViewer.Geometry.Shapes.Geometry2D.Gap(Frame(shapes[0]!, "Cache lookup"), Frame(shapes[1]!, "Cache hit / miss")) >= EdgeLabelSpreading.Gap - 1e-6);
        // Le premier libellé reste au milieu de son lien ; le second a glissé.
        Assert.Equal(lone.LabelCenter.Y, shapes[0]!.LabelCenter.Y, 6);
        Assert.NotEqual(lone.LabelCenter.Y, shapes[1]!.LabelCenter.Y, 6);
    }

    [Fact]
    public void LibellesQuiSeRecouvrent_ComptesParPaire()
    {
        Rect2D?[] labels = [new Rect2D(0, 0, 100, 20), new Rect2D(50, 10, 100, 20), null, new Rect2D(300, 0, 100, 20)];

        Assert.Equal([(0, 1, -10.0)], LayoutEvaluator.FindLabelPairs(labels));
    }
}
