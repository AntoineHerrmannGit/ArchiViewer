using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Tests.Support;
using static ArchiViewer.Tests.Support.PresentationFixture;

namespace ArchiViewer.Tests.Dependencies;

/// <summary>Nature du diagramme dans le panneau des propriétés, et liens circulaires refusés dans l’interface.</summary>
public sealed class DependencyPresentationTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    private (DiagramNode A, DiagramNode B, DiagramNode C) LoadChain(DiagramKind kind)
    {
        var (a, b, c) = (Node(100, 100, title: "A"), Node(400, 100, title: "B"), Node(700, 100, title: "C"));
        _fixture.Diagram.ShowDocument(new DiagramDocument { Kind = kind, Nodes = [a, b, c], Edges = [Edge(a, b), Edge(b, c)] });
        return (a, b, c);
    }

    [Fact]
    public void Nature_VisibleSansSelection_ModifiableEtAnnulable()
    {
        var (a, _, _) = LoadChain(DiagramKind.Drawing);
        var panel = _fixture.Properties.Diagram;
        Assert.True(panel.IsVisible);
        Assert.Equal(DiagramKind.Drawing, panel.Kind);

        panel.Kind = DiagramKind.Dependencies;
        Assert.Equal(DiagramKind.Dependencies, _fixture.Diagram.Editor.Document.Kind);
        Assert.Equal("Nature du diagramme : Dépendances", _fixture.Status);

        _fixture.Diagram.Undo();
        Assert.Equal(DiagramKind.Drawing, panel.Kind);

        _fixture.Diagram.SelectNode(a.Id);
        Assert.False(panel.IsVisible);
    }

    [Fact]
    public void Nature_DependancesRefuseesSiCycle()
    {
        var (a, _, c) = LoadChain(DiagramKind.Drawing);
        _fixture.Diagram.Editor.AddEdge(c.Id, a.Id, EdgeDirection.Forward, EdgeRouting.Straight);
        var panel = _fixture.Properties.Diagram;
        _fixture.Properties.Refresh();

        panel.Kind = DiagramKind.Dependencies;

        Assert.Equal(DiagramKind.Drawing, panel.Kind);
        Assert.Equal(DiagramKind.Drawing, _fixture.Diagram.Editor.Document.Kind);
        Assert.Equal("Le diagramme reste un dessin : il contient une dépendance circulaire (A → B → C → A)", _fixture.Status);
    }

    [Fact]
    public void ClicDeSelection_ApresOptimisation_TracesIntacts()
    {
        // Bogue corrigé : un clic sur une forme (geste de déplacement sans décalage) effaçait les points de passage
        // des liens dont elle n’est qu’une extrémité, sans entrée d’historique.
        var (a, b, _) = LoadChain(DiagramKind.Dependencies);
        var editor = _fixture.Diagram.Editor;
        editor.ApplyLayout(
            new Dictionary<Guid, Point2D> { [a.Id] = new(100, 100), [b.Id] = new(100, 300) },
            new Dictionary<Guid, IReadOnlyList<Point2D>>
            {
                [editor.Document.Edges[0].Id] = [new(150, 230)],
                [editor.Document.Edges[1].Id] = [new(150, 430), new(750, 430)],
            });
        var before = editor.Document.Edges.Select(edge => edge.Waypoints.ToList()).ToList();

        _fixture.Diagram.PointerDownOnNode(b.Id, new Point2D(150, 320), false, 1);
        _fixture.Diagram.PointerMove(new Point2D(150, 320));
        _fixture.Diagram.PointerUp(new Point2D(150, 320));

        Assert.Equal([b.Id], _fixture.Diagram.Selection.NodeIds);
        Assert.Equal(before, editor.Document.Edges.Select(edge => edge.Waypoints.ToList()));
        Assert.All(editor.Document.Edges, edge => Assert.True(edge.HasWaypoints));
    }

    [Fact]
    public void NouveauLien_FermantUnCycle_RefuseAvecMessage()
    {
        var (a, _, c) = LoadChain(DiagramKind.Dependencies);
        var diagram = _fixture.Diagram;

        diagram.StartConnection();
        diagram.PointerDownOnNode(c.Id, default, false, 1);
        diagram.PointerUp(default);
        diagram.PointerDownOnNode(a.Id, default, false, 1);

        Assert.Equal(2, diagram.Editor.Document.Edges.Count);
        Assert.False(diagram.IsConnectionMode);
        Assert.Equal("Lien refusé : il créerait une dépendance circulaire (A → B → C → A)", _fixture.Status);
    }

    [Fact]
    public void ProprietesDuLien_SensEtExtremites_CycleRefuse()
    {
        var (a, b, _) = LoadChain(DiagramKind.Dependencies);
        var diagram = _fixture.Diagram;
        var first = diagram.Editor.Document.Edges[0];
        diagram.SelectEdge(first.Id);
        var panel = _fixture.Properties.Edge;

        panel.Direction = EdgeDirection.Both;
        Assert.Equal(EdgeDirection.Forward, diagram.Editor.Document.Edges[0].Direction);
        Assert.Equal(EdgeDirection.Forward, panel.Direction);
        Assert.Equal("Lien refusé : il créerait une dépendance circulaire (A → B → A)", _fixture.Status);

        diagram.SelectEdge(diagram.Editor.Document.Edges[1].Id);
        panel.TargetId = a.Id;
        Assert.Equal(b.Id, diagram.Editor.Document.Edges[1].SourceId);
        Assert.NotEqual(a.Id, diagram.Editor.Document.Edges[1].TargetId);
        Assert.Equal("Lien refusé : il créerait une dépendance circulaire (A → B → A)", _fixture.Status);
    }
}
