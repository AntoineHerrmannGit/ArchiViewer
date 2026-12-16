using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using ArchiViewer.Presentation.Menus;
using ArchiViewer.Tests.Support;
using static ArchiViewer.Tests.Support.PresentationFixture;

namespace ArchiViewer.Tests.Dependencies;

/// <summary>Choix du moteur d’optimisation selon la nature du diagramme, et application des tracés calculés.</summary>
public sealed class LayoutChoiceTests
{
    private static PresentationFixture TwoEngines() => new(services =>
    {
        services.AddLayoutEngine<ShiftLayoutEngine>();
        services.AddLayoutEngine<RoutingLayoutEngine>();
    });

    private static void LoadPair(PresentationFixture fixture, DiagramKind kind)
    {
        var (a, b) = (Node(100, 100, title: "A"), Node(400, 100, title: "B"));
        fixture.Diagram.ShowDocument(new DiagramDocument { Kind = kind, Nodes = [a, b], Edges = [Edge(a, b)] });
    }

    [Fact]
    public void Catalogue_MoteurConseilleSelonLaNature()
    {
        using var fixture = TwoEngines();
        Assert.Equal("test", fixture.Layouts.RecommendedFor(DiagramKind.Drawing)!.Id);
        Assert.Equal("colonne", fixture.Layouts.RecommendedFor(DiagramKind.Dependencies)!.Id);

        using var single = new PresentationFixture(services => services.AddLayoutEngine<ShiftLayoutEngine>());
        Assert.Equal("test", single.Layouts.RecommendedFor(DiagramKind.Dependencies)!.Id);
    }

    [Theory]
    [InlineData(DiagramKind.Drawing, "Test (conseillé)", "Colonne")]
    [InlineData(DiagramKind.Dependencies, "Test", "Colonne (conseillé)")]
    public void Bouton_PlusieursMoteurs_ProposeLeChoix(DiagramKind kind, string first, string second)
    {
        using var fixture = TwoEngines();
        LoadPair(fixture, kind);
        IReadOnlyList<MenuItemViewModel>? choices = null;
        fixture.Shell.Toolbox.Layout.EngineChoiceRequested += (_, items) => choices = items;

        fixture.Shell.Toolbox.ChooseOptimizerCommand.Execute(null);

        Assert.Equal([first, second], choices!.Select(item => item.Header));
        Assert.All(fixture.Diagram.Editor.Document.Nodes, node => Assert.Equal(100, node.Y));
    }

    [Fact]
    public async Task Bouton_UnSeulMoteur_LanceDirectement()
    {
        using var fixture = new PresentationFixture(services => services.AddLayoutEngine<ShiftLayoutEngine>());
        LoadPair(fixture, DiagramKind.Dependencies);
        var raised = false;
        fixture.Shell.Toolbox.Layout.EngineChoiceRequested += (_, _) => raised = true;

        fixture.Shell.Toolbox.ChooseOptimizerCommand.Execute(null);
        // Attendre la tâche lancée, pas « IsBusy » : l’optimisation peut ne pas avoir encore commencé ici.
        await Assert.IsType<Task>(fixture.Shell.Toolbox.Layout.Command.ExecutionTask, exactMatch: false);

        Assert.False(raised);
        Assert.All(fixture.Diagram.Editor.Document.Nodes, node => Assert.Equal(500, node.Y));
    }

    [Fact]
    public async Task Optimiser_UtiliseLeMoteurConseilleEtAppliqueLesTraces()
    {
        using var fixture = TwoEngines();
        LoadPair(fixture, DiagramKind.Dependencies);

        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);

        var edge = fixture.Diagram.Editor.Document.Edges[0];
        Assert.Equal(EdgeRouting.Manhattan, edge.Routing);
        Assert.Equal([new DiagramPoint(50, 150)], edge.Waypoints);
        Assert.Equal([100d, 300d], fixture.Diagram.Editor.Document.Nodes.Select(node => node.Y));
        fixture.Diagram.Undo();
        Assert.Empty(fixture.Diagram.Editor.Document.Edges[0].Waypoints);
    }

    [Fact]
    public async Task ChoixManuel_AutreMoteurQueLeConseille()
    {
        using var fixture = TwoEngines();
        LoadPair(fixture, DiagramKind.Drawing);
        IReadOnlyList<MenuItemViewModel>? choices = null;
        fixture.Shell.Toolbox.Layout.EngineChoiceRequested += (_, items) => choices = items;
        fixture.Shell.Toolbox.ChooseOptimizerCommand.Execute(null);

        await ((CommunityToolkit.Mvvm.Input.IAsyncRelayCommand)choices![1].Command!).ExecuteAsync(null);

        Assert.Equal([new DiagramPoint(50, 150)], fixture.Diagram.Editor.Document.Edges[0].Waypoints);
    }

    [Fact]
    public void Resultat_TraceDUnLienInconnu_Refuse()
    {
        var document = new DiagramDocument { Nodes = [Node()] };
        var result = new LayoutResult(new Dictionary<Guid, Point2D>(), null,
            new Dictionary<Guid, IReadOnlyList<Point2D>> { [Guid.NewGuid()] = [new Point2D(1, 1)] });

        Assert.StartsWith("La mise en page cite un lien inconnu", Assert.Throws<LayoutException>(() => result.EnsureValidFor(document)).Message);
    }
}
