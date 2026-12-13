using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Search;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Layout;

/// <summary>Dernière passe de l’optimiseur physique : les formes frôlées par un lien en sont écartées.</summary>
public sealed class ClearanceSearchTests
{
    private static readonly IEdgeShapeBuilder EdgeShapes =
        new ServiceCollection().AddArchiViewerGeometry().BuildServiceProvider().GetRequiredService<IEdgeShapeBuilder>();

    private static readonly PhysicsLayoutOptions Options = new();

    private static DiagramNode Node(double x, double y) => new() { X = x, Y = y, Width = 180, Height = 100 };

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target) => new() { SourceId = source.Id, TargetId = target.Id };

    /// <summary>Lien horizontal A → B (centres à y = 50) et une forme C dont le bas est à 5 px au-dessus du lien.</summary>
    private static (LayoutModel Model, DiagramNode C) Grazed()
    {
        var a = Node(0, 0);
        var b = Node(800, 0);
        var c = Node(310, -55);
        return (LayoutModel.Build(new DiagramDocument { Nodes = [a, b, c], Edges = [Edge(a, b)] }), c);
    }

    [Fact]
    public void FormeFroleeParUnLien_EstTropPres_SansPasserDessous()
    {
        var (model, _) = Grazed();
        var evaluator = new LayoutEvaluator(model, EdgeShapes, Options);

        var (link, body, _, _) = Assert.Single(evaluator.FindEdgesNearShapes());
        Assert.Equal((0, 2), (link, body));
        Assert.Equal(0, evaluator.Evaluate().EdgesThroughShapes);
    }

    [Fact]
    public void Degagement_EcarteLaFormeDuBonCote_SansAutreDefaut()
    {
        var (model, _) = Grazed();
        var start = new LayoutEvaluator(model, EdgeShapes, Options).Evaluate();
        var (a, b, y) = (model.CenterX[0], model.CenterX[1], model.CenterY[2]);

        var (score, near, _) = ClearanceSearch.Apply(
            model, start, () => new LayoutEvaluator(model, EdgeShapes, Options), Options, CancellationToken.None);

        Assert.Equal(0, near);
        Assert.Equal((0, 0, 0), (score.Overlaps, score.EdgesThroughShapes, score.Crossings));
        Assert.True(model.CenterY[2] < y, "C s’éloigne vers le haut, du côté où elle était");
        Assert.Equal((a, b), (model.CenterX[0], model.CenterX[1]));
        Assert.Empty(new LayoutEvaluator(model, EdgeShapes, Options).FindEdgesNearShapes());
    }

    [Fact]
    public void Optimiser_FormeFrolee_Degagee()
    {
        var a = Node(0, 0);
        var b = Node(800, 0);
        var c = Node(310, -55);
        var document = new DiagramDocument { Nodes = [a, b, c], Edges = [Edge(a, b)] };

        var report = new PhysicsLayoutEngine(EdgeShapes).Compute(document).Report!;

        Assert.True(report.IsImproved);
        Assert.Equal((1, 0), (report.EdgesNearShapesBefore, report.EdgesNearShapesAfter));
        Assert.Equal(0, report.CrossingsAfter);
    }

    [Fact]
    public void Optimiser_SansMeilleureDisposition_DegageQuandMeme()
    {
        // Disposition déjà bonne : sans le recuit ni les longs déplacements, rien ne vaut mieux que le départ, mais C
        // frôle toujours le lien.
        var a = Node(0, 0);
        var b = Node(800, 0);
        var c = Node(310, -55);
        var document = new DiagramDocument { Nodes = [a, b, c], Edges = [Edge(a, b)] };
        var options = new PhysicsLayoutOptions { Rounds = 0, UseGlobalStarts = false, AnnealingSteps = 0, MinimumImprovement = double.MaxValue };

        var result = new PhysicsLayoutEngine(EdgeShapes, options).Compute(document);

        Assert.Equal((1, 0), (result.Report!.EdgesNearShapesBefore, result.Report.EdgesNearShapesAfter));
        // Positions relatives : le moteur décale tout le diagramme pour garder des coordonnées positives.
        Assert.True(result.NodePositions[c.Id].Y - result.NodePositions[a.Id].Y < c.Y - a.Y);
    }

    [Fact]
    public void Degagement_RefuseUnDeplacementQuiAjouteUnCroisement()
    {
        // C est reliée à D, posée sous le lien A → B : l’écarter vers le haut ferait croiser C → D et A → B.
        var a = Node(0, 0);
        var b = Node(800, 0);
        var c = Node(310, -55);
        var d = Node(310, 400);
        var model = LayoutModel.Build(new DiagramDocument { Nodes = [a, b, c, d], Edges = [Edge(a, b), Edge(c, d)] });
        var start = new LayoutEvaluator(model, EdgeShapes, Options).Evaluate();
        Assert.Equal(1, start.Crossings);

        var (score, _, visible) = ClearanceSearch.Apply(
            model, start, () => new LayoutEvaluator(model, EdgeShapes, Options), Options, CancellationToken.None);

        Assert.True(visible <= 1);
        Assert.Equal(visible, new LayoutEvaluator(model, EdgeShapes, Options).CountVisibleCrossings());
        Assert.Equal(score, new LayoutEvaluator(model, EdgeShapes, Options).Evaluate());
    }
}
