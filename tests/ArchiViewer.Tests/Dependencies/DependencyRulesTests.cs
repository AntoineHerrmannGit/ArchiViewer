using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Persistence.Validation;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Dependencies;

/// <summary>
/// Diagrammes de dépendances : nature du document, dépendances circulaires (graphe, validation, éditeur) et liens
/// à points de passage (format, tracé, déplacements).
/// </summary>
public sealed class DependencyRulesTests
{
    private readonly EditorFixture _fixture = new();

    private static DiagramNode Project(string name, double x = 100, double y = 100) =>
        new() { Title = name + "\nnet10.0", X = x, Y = y, Width = 160, Height = 60 };

    private static DiagramEdge Link(DiagramNode source, DiagramNode target, EdgeDirection direction = EdgeDirection.Forward) =>
        new() { SourceId = source.Id, TargetId = target.Id, Direction = direction };

    // ----- Graphe -----

    [Fact]
    public void Cycle_TrouveEtDecritDansLeSensDesDependances()
    {
        var (a, b, c) = (Project("A"), Project("B"), Project("C"));
        var document = new DiagramDocument { Nodes = [a, b, c], Edges = [Link(a, b), Link(b, c), Link(c, a)] };

        Assert.Equal("A → B → C → A", DependencyGraph.FindCycle(document)!.Description);
        document.Edges.RemoveAt(2);
        Assert.Null(DependencyGraph.FindCycle(document));
    }

    [Fact]
    public void LienADoubleSens_EstUneDependanceCirculaire()
    {
        var (a, b) = (Project("A"), Project("B"));
        var document = new DiagramDocument { Nodes = [a, b], Edges = [Link(a, b, EdgeDirection.Both)] };

        Assert.Equal("A → B → A", DependencyGraph.FindCycle(document)!.Description);
    }

    // ----- Validation -----

    [Fact]
    public void Validation_CycleRefuseSeulementDansUnDiagrammeDeDependances()
    {
        var (a, b) = (Project("A"), Project("B"));
        var document = new DiagramDocument { Nodes = [a, b], Edges = [Link(a, b), Link(b, a)] };
        new DiagramValidator().Validate(document);

        document.Kind = DiagramKind.Dependencies;
        var error = Assert.Throws<InvalidDataException>(() => new DiagramValidator().Validate(document));
        Assert.Equal("Le diagramme de dépendances contient une dépendance circulaire : A → B → A.", error.Message);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(10, double.NaN)]
    public void Validation_PointDePassageInvalide(double x, double y)
    {
        var (a, b) = (Project("A"), Project("B"));
        var edge = Link(a, b);
        edge.Waypoints = [new DiagramPoint(x, y)];
        var error = Assert.Throws<InvalidDataException>(() =>
            new DiagramValidator().Validate(new DiagramDocument { Nodes = [a, b], Edges = [edge] }));
        Assert.Equal(DiagramValidator.InvalidEdgeMessage, error.Message);
    }

    [Fact]
    public void Json_NatureEtPointsDePassageConserves()
    {
        var (a, b) = (Project("A"), Project("B", y: 300));
        var edge = Link(a, b);
        edge.Routing = EdgeRouting.Manhattan;
        edge.Waypoints = [new DiagramPoint(180, 200), new DiagramPoint(180, 250)];
        var document = new DiagramDocument { Kind = DiagramKind.Dependencies, Nodes = [a, b], Edges = [edge] };

        var json = TestServices.Serializer.Serialize(document);
        var read = TestServices.Serializer.Deserialize(json);

        Assert.Contains("\"Kind\": \"Dependencies\"", json);
        Assert.Equal(DiagramKind.Dependencies, read.Kind);
        Assert.Equal(edge.Waypoints, read.Edges[0].Waypoints);
    }

    // ----- Éditeur -----

    private (DiagramNode A, DiagramNode B, DiagramNode C) LoadChain(DiagramKind kind)
    {
        var (a, b, c) = (Project("A"), Project("B", 300), Project("C", 500));
        _fixture.Editor.Load(new DiagramDocument { Kind = kind, Nodes = [a, b, c], Edges = [Link(a, b), Link(b, c)] });
        return (a, b, c);
    }

    [Fact]
    public void Editeur_LienFermantUnCycle_RefuseDansUnDiagrammeDeDependances()
    {
        var (a, b, c) = LoadChain(DiagramKind.Dependencies);
        var editor = _fixture.Editor;

        Assert.Equal("A → B → C → A", editor.FindCycleWith(Link(c, a))!.Description);
        Assert.Null(editor.AddEdge(c.Id, a.Id, EdgeDirection.Forward, EdgeRouting.Straight));
        Assert.False(editor.SetEdgeDirection(editor.Document.Edges[0].Id, EdgeDirection.Both));
        Assert.False(editor.SetEdgeEndpoints(editor.Document.Edges[1].Id, b.Id, a.Id));
        Assert.Equal(2, editor.Document.Edges.Count);
        Assert.False(editor.CanUndo);

        Assert.NotNull(editor.AddEdge(a.Id, c.Id, EdgeDirection.Forward, EdgeRouting.Straight));
    }

    [Fact]
    public void Editeur_DessinLibre_AccepteLesCycles()
    {
        var (a, _, c) = LoadChain(DiagramKind.Drawing);

        Assert.Null(_fixture.Editor.FindCycleWith(Link(c, a)));
        Assert.NotNull(_fixture.Editor.AddEdge(c.Id, a.Id, EdgeDirection.Forward, EdgeRouting.Straight));
    }

    [Fact]
    public void Editeur_PasserEnDependances_RefuseSiUnCycleExiste()
    {
        var (a, _, c) = LoadChain(DiagramKind.Drawing);
        var editor = _fixture.Editor;
        var closing = editor.AddEdge(c.Id, a.Id, EdgeDirection.Forward, EdgeRouting.Straight)!;

        Assert.False(editor.TrySetKind(DiagramKind.Dependencies, out var cycle));
        Assert.Equal("A → B → C → A", cycle!.Description);
        Assert.Equal(DiagramKind.Drawing, editor.Document.Kind);

        editor.DeleteEdge(closing.Id);
        Assert.True(editor.TrySetKind(DiagramKind.Dependencies, out cycle));
        Assert.Null(cycle);
        Assert.Equal(DiagramKind.Dependencies, editor.Document.Kind);
        Assert.True(editor.Undo());
        Assert.Equal(DiagramKind.Drawing, editor.Document.Kind);
    }

    // ----- Points de passage -----

    private (DiagramNode Source, DiagramNode Target, DiagramEdge Edge) LoadRoutedLink()
    {
        var source = Project("Haut", 100, 100);
        var target = Project("Bas", 400, 300);
        var edge = Link(source, target);
        edge.Routing = EdgeRouting.Manhattan;
        edge.Waypoints = [new DiagramPoint(150, 220), new DiagramPoint(450, 220)];
        _fixture.Load([source, target], [edge]);
        return (source, target, edge);
    }

    [Fact]
    public void Trace_SuitLesPointsDePassageAvecDesRaccordsOrthogonaux()
    {
        var (source, target, edge) = LoadRoutedLink();

        var builder = new EdgeShapeBuilder(EdgeRouterCatalog.CreateDefault());
        var points = new ManhattanEdgeRouter().GetRoutePoints(new SingleTargetRoute(edge, source, target, new Point2D(150, 160), new Point2D(450, 300)));
        Assert.Equal([new Point2D(150, 160), new Point2D(150, 220), new Point2D(450, 220), new Point2D(450, 300)], points);
        Assert.Equal([0, 1, 2], builder.Build(edge, source, target).EditHandles.Select(handle => handle.Index));
    }

    [Fact]
    public void Deplacement_LesDeuxExtremites_LesPointsSuivent()
    {
        var (source, target, edge) = LoadRoutedLink();
        var editor = _fixture.Editor;

        var both = new Dictionary<Guid, Point2D> { [source.Id] = new(100, 100), [target.Id] = new(400, 300) };
        editor.PreviewMoveNodes(both, new Vector2D(10, 20));
        Assert.Equal([new DiagramPoint(160, 240), new DiagramPoint(460, 240)], edge.Waypoints);
        editor.PreviewMoveNodes(both, new Vector2D(0, 0));
        Assert.Equal([new DiagramPoint(150, 220), new DiagramPoint(450, 220)], edge.Waypoints);
    }

    [Fact]
    public void Deplacement_SansDecalage_PointsIntacts()
    {
        var (source, _, edge) = LoadRoutedLink();

        _fixture.Editor.PreviewMoveNodes(new Dictionary<Guid, Point2D> { [source.Id] = new(100, 100) }, new Vector2D(0, 0));

        Assert.Equal([new DiagramPoint(150, 220), new DiagramPoint(450, 220)], edge.Waypoints);
    }

    [Fact]
    public void Deplacement_UneSeuleExtremite_CoinVoisinSuitLaForme()
    {
        var (source, target, edge) = LoadRoutedLink();
        var editor = _fixture.Editor;

        // La cible glisse : le dernier coin la suit le long de la piste (qui reste en y = 220), sans saut.
        var targetOnly = new Dictionary<Guid, Point2D> { [target.Id] = new(400, 300) };
        editor.PreviewMoveNodes(targetOnly, new Vector2D(5, 5));
        Assert.Equal([new DiagramPoint(150, 220), new DiagramPoint(455, 220)], edge.Waypoints);
        editor.PreviewMoveNodes(targetOnly, new Vector2D(200, 0));
        Assert.Equal([new DiagramPoint(150, 220), new DiagramPoint(650, 220)], edge.Waypoints);

        // La source glisse : le premier coin la suit, le reste du tracé est gardé.
        var sourceOnly = new Dictionary<Guid, Point2D> { [source.Id] = new(100, 100) };
        editor.PreviewMoveNodes(sourceOnly, new Vector2D(-30, 0));
        Assert.Equal([new DiagramPoint(120, 220), new DiagramPoint(650, 220)], edge.Waypoints);

        var builder = new EdgeShapeBuilder(EdgeRouterCatalog.CreateDefault());
        var start = builder.Build(edge, source, target).Figure.Start;
        // À la verticale du point de passage, 3 px sous le bas de la forme (y = 160).
        Assert.Equal(120, start.X, 9);
        Assert.Equal(160 + NodeOutline.ArrowGap, start.Y, 3);
    }

    [Fact]
    public void Deplacement_TraceImpossible_RevientAuTraceAutomatique()
    {
        var (_, target, edge) = LoadRoutedLink();

        // La cible remonte près de la piste (y = 220) : la piste reste à 12 px au-dessus d’elle.
        var targetOnly = new Dictionary<Guid, Point2D> { [target.Id] = new(400, 300) };
        _fixture.Editor.PreviewMoveNodes(targetOnly, new Vector2D(0, -100));
        Assert.Equal([new DiagramPoint(150, 188), new DiagramPoint(450, 188)], edge.Waypoints);

        // Plus haut, la piste passerait sous la source : retour au tracé automatique.
        _fixture.Editor.PreviewMoveNodes(targetOnly, new Vector2D(0, -150));
        Assert.Empty(edge.Waypoints);

        // De retour plus bas, dans le même geste, le tracé d’origine revient (calcul depuis le début du geste).
        _fixture.Editor.PreviewMoveNodes(targetOnly, new Vector2D(0, 10));
        Assert.Equal([new DiagramPoint(150, 220), new DiagramPoint(450, 220)], edge.Waypoints);
    }

    [Fact]
    public void ExtensionDuCanevas_DecaleAussiLesPointsDePassage()
    {
        var (_, _, edge) = LoadRoutedLink();
        _fixture.Editor.TranslateAll(30, 40);
        Assert.Equal([new DiagramPoint(180, 260), new DiagramPoint(480, 260)], edge.Waypoints);
    }

    [Fact]
    public void ChangerDeTrace_EffaceLesPointsDePassage()
    {
        var (_, _, edge) = LoadRoutedLink();
        _fixture.Editor.SetEdgeRouting(edge.Id, EdgeRouting.Straight);
        Assert.Empty(edge.Waypoints);
    }

    [Fact]
    public void ApplyLayout_PositionsEtTracesEnUneSeuleEntree()
    {
        var (source, target, edge) = LoadRoutedLink();
        edge.Routing = EdgeRouting.Straight;
        var other = Link(target, source);
        _fixture.Editor.Load(new DiagramDocument { Nodes = [source, target], Edges = [edge, other] });

        _fixture.Editor.ApplyLayout(
            new Dictionary<Guid, Point2D> { [source.Id] = new(0, 0), [target.Id] = new(0, 200) },
            new Dictionary<Guid, IReadOnlyList<Point2D>> { [edge.Id] = [new(80, 100), new(80, 150)] });

        Assert.Equal((EdgeRouting.Manhattan, 2), (edge.Routing, edge.Waypoints.Count));
        Assert.Empty(other.Waypoints);
        Assert.Equal((0d, 200d), (target.X, target.Y));
        Assert.True(_fixture.Editor.Undo());
        Assert.False(_fixture.Editor.CanUndo);
    }
}
