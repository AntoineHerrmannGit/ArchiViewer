using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Replay;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Tests.Presentation.Replay;

public class ReplayCameraTests
{
    private static async Task<(PresentationFixture Fixture, ReplaySession Session, List<Rect2D> Areas, Guid First)> OpenAsync()
    {
        var fixture = new PresentationFixture(services =>
            services.TryAddEnumerable(ServiceDescriptor.Singleton<ILayoutEngine, TracingLayoutEngine>()));
        var first = PresentationFixture.Node(100, 100);
        fixture.Load([first, PresentationFixture.Node(400, 100)]);
        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);
        fixture.Shell.Toolbox.ReplayOptimizationCommand.Execute(null);
        var session = fixture.Diagram.Replay!;
        var areas = new List<Rect2D>();
        session.Diagram.ShowAreaRequested += (_, area) => areas.Add(area);
        return (fixture, session, areas, first.Id);
    }

    private static Rect2D Bounds(DiagramViewModel diagram) => CanvasExtent.GetContentBounds(diagram.Editor.Document.Nodes)!.Value;

    [Fact]
    public async Task Relecture_VueSeulementRegardee()
    {
        var (fixture, session, _, _) = await OpenAsync();
        using var _fixture = fixture;

        Assert.True(session.Diagram.IsViewOnly);
        Assert.True(session.Diagram.IsHandMode);
        Assert.False(fixture.Diagram.IsViewOnly);
        Assert.True(session.AutoFit);
    }

    [Fact]
    public async Task RecadrageAutomatique_ToutesLesFormesAChaqueImage()
    {
        var (fixture, session, areas, _) = await OpenAsync();
        using var _fixture = fixture;

        session.Player.LastCommand.Execute(null);

        Assert.Equal(Bounds(session.Diagram), areas[^1]);
        var count = areas.Count;
        session.Player.FirstCommand.Execute(null);
        Assert.Equal(count + 1, areas.Count);
        Assert.Equal(Bounds(session.Diagram), areas[^1]);
    }

    [Fact]
    public async Task SansRecadrage_VueLaisseeALUtilisateur_PuisRetabli()
    {
        var (fixture, session, areas, _) = await OpenAsync();
        using var _fixture = fixture;

        session.AutoFit = false;
        session.Player.LastCommand.Execute(null);
        Assert.Empty(areas);

        session.AutoFit = true;

        Assert.Equal([Bounds(session.Diagram)], areas);
    }

    [Fact]
    public async Task CanevasAgrandiAGauche_ImagesSuivantesDecalees()
    {
        var (fixture, session, _, first) = await OpenAsync();
        using var _fixture = fixture;
        session.AutoFit = false;

        session.Diagram.ExpandCanvas(new CanvasGrowth(1800, 1104, 0, 0));
        Assert.Equal(1900, session.Diagram.Editor.Document.Nodes.Single(node => node.Id == first).X);
        session.Player.LastCommand.Execute(null);

        var node = session.Diagram.Editor.Document.Nodes.Single(node => node.Id == first);
        Assert.Equal(400 + 1800, node.X);
        Assert.Equal(100 + 1104, node.Y);
    }
}
