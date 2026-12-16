using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Layout;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Layout.Physics.Clustering;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Layout;

public sealed class PhysicsLayoutEngineTests
{
    private static readonly IEdgeShapeBuilder EdgeShapes =
        new ServiceCollection().AddArchiViewerGeometry().BuildServiceProvider().GetRequiredService<IEdgeShapeBuilder>();

    private static PhysicsLayoutEngine Engine() => new(EdgeShapes);

    private static DiagramNode Node(double x, double y, DiagramShapeKind shape = DiagramShapeKind.Rectangle, double width = 180, double height = 100, Guid? group = null) =>
        new() { X = x, Y = y, Shape = shape, Width = width, Height = height, GroupId = group };

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target) =>
        new() { SourceId = source.Id, TargetId = target.Id };

    private static DiagramDocument Document(IEnumerable<DiagramNode> nodes, IEnumerable<DiagramEdge>? edges = null) =>
        new() { Nodes = nodes.ToList(), Edges = edges?.ToList() ?? [] };

    /// <summary>Copie du document avec les positions calculées (et les tracés réinitialisés, comme le fait l’éditeur).</summary>
    private static DiagramDocument Apply(DiagramDocument document, LayoutResult result)
    {
        var copy = document.Clone();
        foreach (var node in copy.Nodes)
        {
            if (result.NodePositions.TryGetValue(node.Id, out var position))
                (node.X, node.Y) = (position.X, position.Y);
        }
        foreach (var edge in copy.Edges)
            edge.ResetRoute();
        return copy;
    }

    private static LayoutScore Score(DiagramDocument document) =>
        new LayoutEvaluator(LayoutModel.Build(document), EdgeShapes, new PhysicsLayoutOptions()).Evaluate();

    // ----- Matrice d’adjacence -----

    [Fact]
    public void Matrice_DeuxTrianglesEntrelaces_SontSepaesEnDeuxFamilles()
    {
        // Formes 0, 2, 4 reliées entre elles ; formes 1, 3, 5 aussi ; un seul lien entre les deux familles.
        IReadOnlyList<int>[] neighbors =
        [
            [2, 4], [3, 5], [0, 4], [1, 5], [0, 2, 5], [1, 3, 4]
        ];

        var order = AdjacencyOrdering.Order(neighbors);
        var blocks = AdjacencyOrdering.FindBlocks(neighbors);

        Assert.Equal([0, 1, 2, 3, 4, 5], order.Order());
        Assert.True(AdjacencyOrdering.LinearArrangementCost(order, neighbors) <
                    AdjacencyOrdering.LinearArrangementCost([0, 1, 2, 3, 4, 5], neighbors));
        Assert.Equal(blocks[0], blocks[2]);
        Assert.Equal(blocks[0], blocks[4]);
        Assert.Equal(blocks[1], blocks[3]);
        Assert.Equal(blocks[1], blocks[5]);
        Assert.NotEqual(blocks[0], blocks[1]);
    }

    [Fact]
    public void Matrice_PermutationAppliqueeAuxLignesEtAuxColonnes_ResteSymetrique()
    {
        IReadOnlyList<int>[] neighbors = [[3], [2], [1, 3], [0, 2]];
        var order = AdjacencyOrdering.Order(neighbors);
        var matrix = AdjacencyOrdering.ReorderedMatrix(order, neighbors);

        for (var row = 0; row < 4; row++)
        {
            for (var column = 0; column < 4; column++)
                Assert.Equal(matrix[row, column], matrix[column, row]);
        }
        Assert.Equal(6, Enumerable.Range(0, 4).Sum(row => Enumerable.Range(0, 4).Count(column => matrix[row, column])));
    }

    [Fact]
    public void Matrice_FormesIsolees_SansFamille()
    {
        IReadOnlyList<int>[] neighbors = [[], [], []];
        Assert.Equal([-1, -1, -1], AdjacencyOrdering.FindBlocks(neighbors));
    }

    // ----- Géométrie -----

    [Fact]
    public void LienSousForme_TientCompteDeLaVraieForme()
    {
        // Segment qui coupe le coin du rectangle englobant, hors de l’ellipse et du losange.
        var bounds = new Rect2D(0, 0, 200, 100);
        var from = new Point2D(-10, 20);
        var to = new Point2D(30, -10);

        Assert.True(Geometry2D.SegmentEntersShape(from, to, bounds, DiagramShapeKind.Rectangle, 2));
        Assert.False(Geometry2D.SegmentEntersShape(from, to, bounds, DiagramShapeKind.Ellipse, 2));
        Assert.False(Geometry2D.SegmentEntersShape(from, to, bounds, DiagramShapeKind.Diamond, 2));
        Assert.True(Geometry2D.SegmentEntersShape(new Point2D(-10, 50), new Point2D(210, 50), bounds, DiagramShapeKind.Diamond, 2));
    }

    [Fact]
    public void Ecart_NegatifQuandLesFormesSeChevauchent()
    {
        Assert.Equal(-30, Geometry2D.Gap(new Rect2D(0, 0, 100, 100), new Rect2D(70, 10, 100, 100)));
        Assert.Equal(50, Geometry2D.Gap(new Rect2D(0, 0, 100, 100), new Rect2D(150, 0, 100, 100)));
        Assert.Equal(5, Geometry2D.Gap(new Rect2D(0, 0, 100, 100), new Rect2D(103, 104, 10, 10)), 6);
    }

    // ----- Évaluation -----

    [Fact]
    public void Evaluation_CompteChevauchementsLiensSousFormeEtCroisements()
    {
        var a = Node(0, 0);
        var b = Node(700, 0);
        var middle = Node(350, 0);
        var overlapping = Node(380, 40);
        var c = Node(0, 300);
        var d = Node(700, 300);
        var score = Score(Document([a, b, middle, overlapping, c, d], [Edge(a, b), Edge(a, d), Edge(c, b)]));

        Assert.Equal(1, score.Overlaps);
        Assert.True(score.EdgesThroughShapes >= 2);
        Assert.Equal(1, score.Crossings);
    }

    [Fact]
    public void Evaluation_LiensPartantDeLaMemeForme_NeSeCroisentPas()
    {
        var hub = Node(300, 300);
        var score = Score(Document([hub, Node(0, 0), Node(600, 0), Node(0, 600)],
            [Edge(hub, Node(0, 0)), Edge(hub, Node(600, 0))]));
        Assert.Equal(0, score.Crossings);
    }

    // ----- Modèle -----

    [Fact]
    public void Modele_TexteRelie_SatelliteDeLaFormeLaPlusProche_TexteLibre_Libre()
    {
        var shape = Node(0, 200);
        var farShape = Node(800, 200);
        var title = Node(0, 140, DiagramShapeKind.Text, height: 40);
        var free = Node(400, 600, DiagramShapeKind.Text, height: 40);
        var model = LayoutModel.Build(Document([shape, farShape, title, free], [Edge(title, shape), Edge(title, farShape)]));

        Assert.Equal(0, model.Owner[2]);
        Assert.Equal(3, model.Owner[3]);
        Assert.True(model.IsFreeText[3]);
        Assert.DoesNotContain(2, model.Movers);
    }

    // ----- Moteur -----

    [Fact]
    public void Optimiser_SepareLesFormesQuiSeChevauchent()
    {
        var nodes = new[] { Node(100, 100), Node(150, 120), Node(130, 90) };
        var document = Document(nodes, [Edge(nodes[0], nodes[1])]);

        var result = Engine().Compute(document);

        Assert.True(result.Report!.IsImproved);
        Assert.Equal(0, Score(Apply(document, result)).Overlaps);
        Assert.Equal(0, result.Report.OverlapsAfter);
    }

    [Fact]
    public void Optimiser_AvecLesNouvellesFormes_SansChevauchementNiLienSousUneForme()
    {
        var shapes = new[]
        {
            DiagramShapeKind.Triangle, DiagramShapeKind.Hexagon, DiagramShapeKind.Octagon, DiagramShapeKind.Parallelogram,
            DiagramShapeKind.Cylinder, DiagramShapeKind.Document, DiagramShapeKind.Cloud
        };
        var nodes = shapes.Select((shape, index) => Node(100 + index * 60, 100 + index % 2 * 40, shape)).ToArray();
        var document = Document(nodes, [.. nodes.Skip(1).Select((node, index) => Edge(nodes[index], node)), Edge(nodes[0], nodes[^1])]);

        var result = Engine().Compute(document);

        Assert.Equal(0, result.Report!.OverlapsAfter);
        Assert.Equal(0, result.Report.EdgesThroughShapesAfter);
        Assert.Equal(result.NodePositions, Engine().Compute(document).NodePositions);
    }

    [Fact]
    public void Optimiser_GardeLesPointsDAttacheQuiNeNuisentPas()
    {
        var nodes = new[] { Node(100, 100), Node(150, 120), Node(130, 90) };
        var edge = Edge(nodes[0], nodes[1]);
        edge.Routing = EdgeRouting.Manhattan;
        edge.SourceAnchor = new EdgeAnchor(NodeSide.Right, 0);
        var document = Document(nodes, [edge]);

        var result = Engine().Compute(document);

        Assert.True(result.Report!.IsImproved);
        Assert.Equal(new EdgeAnchorPair(new EdgeAnchor(NodeSide.Right, 0), null), Assert.Single(result.EdgeAnchors!).Value);
    }

    [Fact]
    public void PointsDAttache_EffacesSIlsFontPasserLeLienSousUneForme()
    {
        // A et B alignés : le lien automatique est droit. Fixé en haut des deux formes, il fait un U qui passe sous C.
        var (a, b, c) = (Node(0, 300), Node(800, 300), Node(400, 240, height: 60));
        var edge = Edge(a, b);
        edge.Routing = EdgeRouting.Manhattan;
        (edge.SourceAnchor, edge.TargetAnchor) = (new EdgeAnchor(NodeSide.Top, 0), new EdgeAnchor(NodeSide.Top, 0));
        var model = LayoutModel.Build(Document([a, b, c], [edge]));
        var evaluate = () => new LayoutEvaluator(model, EdgeShapes, new PhysicsLayoutOptions()).Evaluate();
        var initial = evaluate();
        Assert.Equal(1, initial.EdgesThroughShapes);

        var score = AnchorPruning.Apply(model, initial, evaluate);

        Assert.Equal(0, score.EdgesThroughShapes);
        Assert.NotEqual((new EdgeAnchor(NodeSide.Top, 0), new EdgeAnchor(NodeSide.Top, 0)),
            (model.Links.Single().Edge.SourceAnchor, model.Links.Single().Edge.TargetAnchor));
    }

    [Fact]
    public void Optimiser_DegageLaFormeSousUnLien()
    {
        var a = Node(0, 300);
        var b = Node(800, 300);
        var obstacle = Node(400, 300);
        var document = Document([a, b, obstacle], [Edge(a, b)]);
        Assert.Equal(1, Score(document).EdgesThroughShapes);

        var result = Engine().Compute(document);

        Assert.Equal(0, Score(Apply(document, result)).EdgesThroughShapes);
        Assert.Equal(0, result.Report!.EdgesThroughShapesAfter);
    }

    [Fact]
    public void Avancement_CroissantJusquaUn_SansChangerLeResultat()
    {
        var a = Node(0, 0);
        var b = Node(500, 0);
        var c = Node(0, 400);
        var d = Node(500, 400);
        var document = Document([a, b, c, d], [Edge(a, d), Edge(b, c)]);
        var progress = new RecordingProgress<LayoutProgress>();

        var followed = Engine().Compute(document, progress: progress);
        var alone = Engine().Compute(document);

        Assert.Equal(alone.NodePositions, followed.NodePositions);
        var fractions = progress.Values.Select(value => value.Fraction).ToList();
        Assert.True(fractions.Count > 2);
        Assert.All(fractions.Zip(fractions.Skip(1)), pair => Assert.True(pair.First <= pair.Second));
        Assert.Equal(1, fractions[^1]);
        var last = progress.Values[^1];
        Assert.Equal(followed.Report!.CrossingsBefore, last.Initial!.Crossings);
        Assert.Equal(followed.Report.CrossingsAfter, last.Best!.Crossings);
    }

    [Fact]
    public void Optimiser_SupprimeUnCroisementEnEchangeantDeuxFormes()
    {
        // A–D et B–C forment un X ; échanger A et B (ou C et D) le défait.
        var a = Node(0, 0);
        var b = Node(500, 0);
        var c = Node(0, 400);
        var d = Node(500, 400);
        var document = Document([a, b, c, d], [Edge(a, d), Edge(b, c)]);
        Assert.Equal(1, Score(document).Crossings);

        var result = Engine().Compute(document);

        Assert.Equal((1, 0), (result.Report!.CrossingsBefore, result.Report.CrossingsAfter));
        Assert.Equal(0, Score(Apply(document, result)).Crossings);
    }

    [Fact]
    public void Optimiser_TexteRelieGardeExactementSaPositionParRapportASaForme()
    {
        var shape = Node(100, 200);
        var title = Node(110, 150, DiagramShapeKind.Text, width: 160, height: 40);
        var crowd = Node(120, 210);
        var other = Node(600, 200);
        var document = Document([shape, title, crowd, other], [Edge(title, shape), Edge(shape, other)]);

        var result = Engine().Compute(document);

        var shapeAfter = result.NodePositions[shape.Id];
        var titleAfter = result.NodePositions[title.Id];
        Assert.Equal(title.X - shape.X, titleAfter.X - shapeAfter.X, 6);
        Assert.Equal(title.Y - shape.Y, titleAfter.Y - shapeAfter.Y, 6);
        Assert.Equal(0, Score(Apply(document, result)).Overlaps);
    }

    [Fact]
    public void Optimiser_GroupesRassemblesEtDistincts()
    {
        var red = Guid.NewGuid();
        var blue = Guid.NewGuid();
        // Les deux groupes sont mélangés au départ.
        var nodes = new[]
        {
            Node(0, 0, group: red), Node(300, 0, group: blue), Node(600, 0, group: red),
            Node(0, 300, group: blue), Node(300, 300, group: red), Node(600, 300, group: blue)
        };
        var document = Document(nodes);

        var result = Engine().Compute(document);
        var after = Apply(document, result);

        static Point2D Center(DiagramNode node) => new(node.X + node.Width / 2, node.Y + node.Height / 2);
        static double Distance(Point2D first, Point2D second) => (first - second).Length;
        var members = after.Nodes.GroupBy(node => node.GroupId).ToArray();
        foreach (var group in members)
        {
            var own = group.Select(Center).ToArray();
            var strangers = after.Nodes.Where(node => node.GroupId != group.Key).Select(Center).ToArray();
            var intra = own.SelectMany((p, i) => own.Skip(i + 1).Select(q => Distance(p, q))).Average();
            var inter = own.Average(p => strangers.Min(q => Distance(p, q)));
            Assert.True(intra < inter, $"Groupe mal distingué : intra {intra:F0}, inter {inter:F0}");
        }
        Assert.Equal(0, Score(after).Overlaps);
    }

    [Fact]
    public void Optimiser_DiagrammeDejaCorrect_NeBougePas()
    {
        var a = Node(0, 0);
        var b = Node(360, 0);
        var document = Document([a, b], [Edge(a, b)]);

        var result = Engine().Compute(document);

        Assert.False(result.Report!.IsImproved);
        Assert.Empty(result.NodePositions);
    }

    [Fact]
    public void Optimiser_Deterministe()
    {
        var document = TestServices.Serializer.Deserialize(File.ReadAllText(TestServices.DemoPath));

        var first = Engine().Compute(document.Clone());
        var second = Engine().Compute(document.Clone());

        Assert.Equal(first.NodePositions.OrderBy(pair => pair.Key), second.NodePositions.OrderBy(pair => pair.Key));
    }

    [Fact]
    public void Optimiser_CoordonneesPositivesParDecalageDEnsemble()
    {
        var nodes = new[] { Node(0, 0), Node(10, 10), Node(5, 0) };
        var document = Document(nodes);

        var result = Engine().Compute(document);

        result.EnsureValidFor(document);
        Assert.Contains(result.NodePositions.Values, position => position.X == 0);
        Assert.Contains(result.NodePositions.Values, position => position.Y == 0);
    }

    [Fact]
    public void Optimiser_Demo_SansChevauchementNiLienSousFormeNiCroisementEnPlus()
    {
        var document = TestServices.Serializer.Deserialize(File.ReadAllText(TestServices.DemoPath));
        var before = Score(document);

        var result = Engine().Compute(document);
        var after = Score(Apply(document, result));

        result.EnsureValidFor(document);
        Assert.Equal(0, after.Overlaps);
        Assert.Equal(0, after.EdgesThroughShapes);
        Assert.True(before.EdgesThroughShapes > 0);
        Assert.True(after.Crossings <= before.Crossings);
        Assert.Equal(document.Nodes.Count, result.NodePositions.Count);
    }

    [Fact]
    public void Optimiser_Annulation()
    {
        var document = TestServices.Serializer.Deserialize(File.ReadAllText(TestServices.DemoPath));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => Engine().Compute(document, cancellation.Token));
    }

    [Fact]
    public void Enregistrement_MoteurParDefautDuCatalogue()
    {
        var catalog = new ServiceCollection().AddArchiViewerPhysicsLayout().BuildServiceProvider().GetRequiredService<ILayoutEngineCatalog>();

        Assert.IsType<PhysicsLayoutEngine>(catalog.Default);
        Assert.Equal("physique", catalog.Default!.Id);
    }
}
