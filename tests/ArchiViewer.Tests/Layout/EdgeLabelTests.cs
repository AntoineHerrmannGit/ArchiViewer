using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Layout;

/// <summary>Libellés des liens : leur cadre ne doit ni recouvrir une forme ni être recouvert par elle.</summary>
public sealed class EdgeLabelTests
{
    private static readonly IEdgeShapeBuilder EdgeShapes =
        new ServiceCollection().AddArchiViewerGeometry().BuildServiceProvider().GetRequiredService<IEdgeShapeBuilder>();

    private static DiagramNode Node(double x, double y, double width = 180, double height = 100) =>
        new() { X = x, Y = y, Width = width, Height = height };

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target, string label = "Flux de commandes") =>
        new() { SourceId = source.Id, TargetId = target.Id, Label = label };

    private static LayoutEvaluator Evaluator(DiagramDocument document, IEdgeLabelMeasurer? labels = null) =>
        new(LayoutModel.Build(document, labels), EdgeShapes, new PhysicsLayoutOptions());

    private static DiagramDocument Optimize(DiagramDocument document, IEdgeLabelMeasurer? labels = null)
    {
        var result = new PhysicsLayoutEngine(EdgeShapes, null, labels).Compute(document);
        var copy = document.Clone();
        foreach (var node in copy.Nodes)
        {
            if (result.NodePositions.TryGetValue(node.Id, out var position))
                (node.X, node.Y) = (position.X, position.Y);
        }
        foreach (var edge in copy.Edges)
            edge.ClearRouteOffsets();
        return copy;
    }

    /// <summary>Lien horizontal A → B (centres à y = 50) et une forme C posée juste au-dessus du milieu du lien.</summary>
    private static DiagramDocument LabelUnderShape(string label)
    {
        var a = Node(0, 0);
        var b = Node(700, 0);
        var c = Node(350, -55, 100, 100); // bas de C à y = 45 : le trait passe dessous, pas le libellé
        return new DiagramDocument { Nodes = [a, b, c], Edges = [Edge(a, b, label)] };
    }

    // ----- Mesure -----

    [Fact]
    public void Estimation_LibelleVideNonAffiche()
    {
        Assert.Null(EstimatedEdgeLabelMeasurer.Instance.Measure(null));
        Assert.Null(EstimatedEdgeLabelMeasurer.Instance.Measure("  "));
    }

    [Fact]
    public void Estimation_UneLignePuisRetourALaLigneSousLaLargeurMaximale()
    {
        var shortLabel = EstimatedEdgeLabelMeasurer.Instance.Measure("Requête")!.Value;
        Assert.Equal(7 * 11 * 0.56 + 8, shortLabel.Width, 9);
        Assert.Equal(11 * 1.34 + 4, shortLabel.Height, 9);

        var longLabel = EstimatedEdgeLabelMeasurer.Instance.Measure(
            "Un libellé nettement plus long que la largeur maximale, qui passe donc à la ligne")!.Value;
        Assert.True(longLabel.Width <= EdgeLabelStyle.MaximumWidth);
        Assert.True(longLabel.Height >= 2 * 11 * 1.34 + 4);
    }

    [Fact]
    public void Geometrie_EnregistreLEstimationParDefaut() =>
        Assert.IsType<EstimatedEdgeLabelMeasurer>(
            new ServiceCollection().AddArchiViewerGeometry().BuildServiceProvider().GetRequiredService<IEdgeLabelMeasurer>());

    // ----- Évaluation -----

    [Fact]
    public void Evaluation_LibelleSousUneForme_EstUnChevauchement()
    {
        var evaluator = Evaluator(LabelUnderShape("Flux de commandes"));
        var score = evaluator.Evaluate();

        Assert.Equal((1, 0), (score.Overlaps, score.EdgesThroughShapes));
        var (link, body, _) = Assert.Single(evaluator.FindLabelOverlaps());
        Assert.Equal((0, 2), (link, body));
        Assert.Equal(0, Evaluator(LabelUnderShape(" ")).Evaluate().Overlaps);
    }

    [Fact]
    public void Evaluation_LienVersUnTexteColle_Ignore()
    {
        var shape = Node(0, 0);
        var title = new DiagramNode { Shape = DiagramShapeKind.Text, X = 0, Y = -40, Width = 180, Height = 30 };
        var document = new DiagramDocument { Nodes = [shape, title], Edges = [Edge(title, shape, "titre")] };
        Assert.Empty(Evaluator(document).FindLabelOverlaps());
    }

    // ----- Optimisation -----

    [Fact]
    public void Optimiser_DegageLaFormePoseeSurLeLibelle()
    {
        var after = Optimize(LabelUnderShape("Flux de commandes"));
        Assert.Empty(Evaluator(after).FindLabelOverlaps());
        Assert.Equal(0, Evaluator(after).Evaluate().Overlaps);
    }

    [Fact]
    public void Optimiser_LienTropCourtPourSonLibelle_EstAllonge()
    {
        var a = Node(0, 0);
        var b = Node(220, 0);
        var document = new DiagramDocument
        {
            Nodes = [a, b],
            Edges = [Edge(a, b, "Un libellé long qui ne tient pas entre les deux formes")]
        };
        Assert.NotEmpty(Evaluator(document).FindLabelOverlaps());

        Assert.Empty(Evaluator(Optimize(document)).FindLabelOverlaps());
    }

    [Fact]
    public void Optimiser_UtiliseLaMesureFournie()
    {
        var large = new FixedMeasurer(new Size2D(300, 120));
        var document = LabelUnderShape("x");
        document.Nodes[2].Y = -100; // loin du petit libellé estimé (y ≥ 40), mais sur le grand cadre mesuré (y ≥ −10)
        Assert.Empty(Evaluator(document).FindLabelOverlaps());
        Assert.NotEmpty(Evaluator(document, large).FindLabelOverlaps());

        Assert.Empty(Evaluator(Optimize(document, large), large).FindLabelOverlaps());
    }

    private sealed class FixedMeasurer(Size2D size) : IEdgeLabelMeasurer
    {
        public Size2D? Measure(string? label) => EdgeLabelStyle.IsVisible(label) ? size : null;
    }
}
