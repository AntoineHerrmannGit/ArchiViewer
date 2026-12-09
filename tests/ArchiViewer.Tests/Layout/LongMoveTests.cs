using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Search;
using ArchiViewer.Layout.Physics.Starts;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Layout;

/// <summary>
/// Longs déplacements : cas construits où la bonne disposition demande de déplacer des formes loin de leur place.
/// Chaque test vérifie aussi que le moteur privé du mécanisme testé n’y arrive pas, pour que le cas reste probant.
/// </summary>
public sealed class LongMoveTests
{
    private static readonly IEdgeShapeBuilder EdgeShapes =
        new ServiceCollection().AddArchiViewerGeometry().BuildServiceProvider().GetRequiredService<IEdgeShapeBuilder>();

    /// <summary>Moteur réduit aux mécanismes d’avant : relaxation, obstacles et échanges sur les croisements.</summary>
    private static readonly PhysicsLayoutOptions LocalOnly = new()
    {
        MaximumRelocationEvaluations = 0,
        MaximumBlockEvaluations = 0,
        AnnealingSteps = 0,
        UseGlobalStarts = false
    };

    private static DiagramNode Node(double x, double y) => new() { X = x, Y = y, Width = 180, Height = 100 };

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target) => new() { SourceId = source.Id, TargetId = target.Id };

    /// <summary>Grille 4 × 4 reliée à ses voisins, formes mélangées par la permutation fixe i → i·pas mod 16.</summary>
    private static DiagramDocument ScrambledGrid(int step)
    {
        const int size = 4;
        const int count = size * size;
        var nodes = Enumerable.Range(0, count).Select(index =>
        {
            var place = index * step % count;
            return Node(place % size * 320, place / size * 240);
        }).ToList();
        var edges = new List<DiagramEdge>();
        for (var index = 0; index < count; index++)
        {
            if (index % size < size - 1)
                edges.Add(Edge(nodes[index], nodes[index + 1]));
            if (index / size < size - 1)
                edges.Add(Edge(nodes[index], nodes[index + size]));
        }
        return new DiagramDocument { Nodes = nodes, Edges = edges };
    }

    /// <summary>
    /// Deux familles côte à côte (deux colonnes chacune, reliées en échelle). La famille de gauche est à l’envers :
    /// les trois liens entre les familles se croisent tous. Il faut la retourner d’un bloc.
    /// </summary>
    private static DiagramDocument MirroredFamilies()
    {
        DiagramNode[] Column(double x) => Enumerable.Range(0, 3).Select(row => Node(x, row * 250)).ToArray();
        var (outerLeft, left, right, outerRight) = (Column(-350), Column(0), Column(900), Column(1250));
        var edges = new List<DiagramEdge>();
        for (var row = 0; row < 3; row++)
        {
            edges.Add(Edge(left[row], outerLeft[row]));
            edges.Add(Edge(right[row], outerRight[row]));
            edges.Add(Edge(left[row], right[2 - row]));
        }
        foreach (var column in new[] { outerLeft, left, right, outerRight })
        {
            for (var row = 1; row < 3; row++)
                edges.Add(Edge(column[row - 1], column[row]));
        }
        return new DiagramDocument { Nodes = [.. outerLeft, .. left, .. right, .. outerRight], Edges = edges };
    }

    private static LayoutScore Optimize(DiagramDocument document, PhysicsLayoutOptions options)
    {
        var result = new PhysicsLayoutEngine(EdgeShapes, options).Compute(document);
        var copy = document.Clone();
        foreach (var node in copy.Nodes)
        {
            if (result.NodePositions.TryGetValue(node.Id, out var position))
                (node.X, node.Y) = (position.X, position.Y);
        }
        return new LayoutEvaluator(LayoutModel.Build(copy), EdgeShapes, new PhysicsLayoutOptions()).Evaluate();
    }

    private static void AssertSolved(LayoutScore score)
    {
        Assert.Equal(0, score.Overlaps);
        Assert.Equal(0, score.EdgesThroughShapes);
        Assert.Equal(0, score.Crossings);
    }

    // ----- Moteur complet -----

    [Theory]
    [InlineData(3)]
    [InlineData(7)]
    public void GrilleMelangee_RetrouveUneDispositionSansCroisement(int step)
    {
        var document = ScrambledGrid(step);
        Assert.True(Optimize(document, LocalOnly).Crossings > 0);
        AssertSolved(Optimize(document, new PhysicsLayoutOptions()));
    }

    [Fact]
    public void FamilleALEnvers_EstRetournee()
    {
        var document = MirroredFamilies();
        Assert.Equal(3, Optimize(document, LocalOnly).Crossings);
        AssertSolved(Optimize(document, new PhysicsLayoutOptions()));
    }

    // ----- Chaque mécanisme seul -----

    [Fact]
    public void Relocalisations_SeulesSuffisentPourLaGrille()
    {
        var document = ScrambledGrid(3);
        AssertSolved(Optimize(document, LocalOnly with { MaximumRelocationEvaluations = 160 }));
    }

    [Fact]
    public void Recuit_SeulSuffitPourLesFamillesALEnvers()
    {
        AssertSolved(Optimize(MirroredFamilies(), LocalOnly with { AnnealingSteps = 120 }));
    }

    [Fact]
    public void DepartsGlobaux_SeulsSuffisentPourLaGrille()
    {
        AssertSolved(Optimize(ScrambledGrid(7), LocalOnly with { UseGlobalStarts = true }));
    }

    [Fact]
    public void Blocs_RetournementEtRotationAutourDuCentre_AncragesEtSatellitesSuivent()
    {
        var a = Node(0, 0);
        var b = Node(400, 0);
        var c = Node(400, 200);
        var title = new DiagramNode { Shape = DiagramShapeKind.Text, X = 400, Y = -60, Width = 120, Height = 30 };
        var model = LayoutModel.Build(new DiagramDocument
        {
            Nodes = [a, b, c, title],
            Edges = [Edge(a, b), Edge(b, c), Edge(title, b)]
        });
        int[] block = [0, 1, 2];
        var (centerX, centerY) = (block.Average(i => model.CenterX[i]), block.Average(i => model.CenterY[i]));
        var titleOffset = (model.CenterX[3] - model.CenterX[1], model.CenterY[3] - model.CenterY[1]);

        BlockMoveSearch.Apply(model, block, BlockTransform.MirrorHorizontally);
        Assert.Equal(2 * centerX - 490, model.CenterX[1], 9);
        Assert.Equal(model.CenterX[1], model.AnchorX[1], 9);

        BlockMoveSearch.Apply(model, block, BlockTransform.RotateHalf);
        Assert.Equal(centerX, block.Average(i => model.CenterX[i]), 9);
        Assert.Equal(centerY, block.Average(i => model.CenterY[i]), 9);
        Assert.Equal(titleOffset, (model.CenterX[3] - model.CenterX[1], model.CenterY[3] - model.CenterY[1]));
    }

    [Fact]
    public void DepartParCouches_SuitLeSensDesLiensEtRompLesCycles()
    {
        var (a, b, c) = (Node(0, 500), Node(0, 0), Node(500, 250));
        var model = LayoutModel.Build(new DiagramDocument
        {
            Nodes = [a, b, c],
            Edges = [Edge(a, b), Edge(b, c), Edge(c, a)]
        });

        var vertical = GlobalStarts.Layered(model, new PhysicsLayoutOptions(), vertical: true);
        Assert.True(vertical[0].Y < vertical[1].Y && vertical[1].Y < vertical[2].Y);
        var horizontal = GlobalStarts.Layered(model, new PhysicsLayoutOptions(), vertical: false);
        Assert.True(horizontal[0].X < horizontal[1].X && horizontal[1].X < horizontal[2].X);
    }

    [Fact]
    public void Departs_UtilisateurDAbordPuisDepartsGlobaux_GrainesDistinctes()
    {
        var options = new PhysicsLayoutOptions();
        var plans = PhysicsLayoutEngine.StartPlans(options);

        Assert.Equal(
            [StartKind.Current, StartKind.Current, StartKind.Current, StartKind.Current,
             StartKind.LayeredVertical, StartKind.LayeredHorizontal, StartKind.FamilyGrid],
            plans.Select(plan => plan.Kind));
        Assert.Equal(plans.Count, plans.Select(plan => plan.Options.AnnealingSeed).Distinct().Count());
        Assert.Equal(options.AnnealingSeed, plans[0].Options.AnnealingSeed);
        Assert.Equal(4, PhysicsLayoutEngine.StartPlans(options with { UseGlobalStarts = false }).Count);
    }

    [Fact]
    public void SuitePseudoAleatoire_ReproductibleEtBornee()
    {
        var first = new DeterministicRandom(42);
        var second = new DeterministicRandom(42);
        for (var draw = 0; draw < 100; draw++)
        {
            Assert.Equal(first.NextUInt64(), second.NextUInt64());
            var value = first.NextDouble();
            Assert.Equal(value, second.NextDouble());
            Assert.InRange(value, 0, 0.9999999999);
            Assert.InRange(first.Next(7), 0, 6);
            second.Next(7);
        }
    }
}
