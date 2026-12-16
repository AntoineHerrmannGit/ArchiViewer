using ArchiViewer.Layout;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Tests.Presentation.Replay;

public class ReplayIntegrationTests
{
    private static PresentationFixture Fixture() =>
        new(services => services.TryAddEnumerable(ServiceDescriptor.Singleton<ILayoutEngine, TracingLayoutEngine>()));

    [Fact]
    public void AvantOptimisation_RienARejouer()
    {
        using var fixture = Fixture();
        fixture.Load([PresentationFixture.Node(100, 100), PresentationFixture.Node(400, 100)]);

        Assert.False(fixture.Shell.Toolbox.ReplayOptimizationCommand.CanExecute(null));
        Assert.Null(fixture.Diagram.LastOptimization);
    }

    [Fact]
    public async Task Optimisation_EnregistreeEtRejouable_SansToucherAuDiagramme()
    {
        using var fixture = Fixture();
        var a = PresentationFixture.Node(100, 100);
        fixture.Load([a, PresentationFixture.Node(400, 100)]);

        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);

        var recorded = fixture.Diagram.LastOptimization!;
        Assert.Equal("Moteur enregistré", recorded.EngineName);
        Assert.Equal(100, recorded.Before.Nodes.Single(node => node.Id == a.Id).X);
        Assert.Equal(400, fixture.Diagram.Editor.Document.Nodes.Single(node => node.Id == a.Id).X);
        Assert.True(fixture.Shell.Toolbox.ReplayOptimizationCommand.CanExecute(null));
        var canUndo = fixture.Diagram.Editor.CanUndo;

        fixture.Shell.Toolbox.ReplayOptimizationCommand.Execute(null);

        var session = fixture.Diagram.Replay!;
        Assert.True(fixture.Diagram.IsReplaying);
        Assert.NotSame(fixture.Diagram, session.Diagram);
        Assert.Equal("Relecture de l’optimisation : Moteur enregistré", session.Player.Title);
        // La relecture commence sur la disposition d’avant, dans son propre diagramme.
        Assert.Equal(100, session.Diagram.Editor.Document.Nodes.Single(node => node.Id == a.Id).X);
        session.Player.LastCommand.Execute(null);
        Assert.Equal(400, session.Diagram.Editor.Document.Nodes.Single(node => node.Id == a.Id).X);
        Assert.False(session.Diagram.Editor.CanUndo);
        Assert.Equal("Disposition retenue : Départ 1 : disposition actuelle (0 faute grave, 0 croisement, coût 0)",
            session.Player.EndMessage);

        session.Player.CloseCommand.Execute(null);

        Assert.False(fixture.Diagram.IsReplaying);
        Assert.Null(fixture.Diagram.Replay);
        Assert.True(session.Diagram.IsReleased);
        Assert.Equal(400, fixture.Diagram.Editor.Document.Nodes.Single(node => node.Id == a.Id).X);
        Assert.Equal(canUndo, fixture.Diagram.Editor.CanUndo);
        Assert.True(fixture.Shell.Toolbox.ReplayOptimizationCommand.CanExecute(null));
    }

    [Fact]
    public async Task Optimisation_CourbesEnDirectPendantLeCalculSeulement()
    {
        var engine = new TracingLayoutEngine();
        using var fixture = new PresentationFixture(services =>
            services.TryAddEnumerable(ServiceDescriptor.Singleton<ILayoutEngine>(engine)));
        fixture.Load([PresentationFixture.Node(100, 100), PresentationFixture.Node(400, 100)]);
        engine.LiveProbe = () => fixture.Diagram.LiveCurves is not null;

        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);

        Assert.True(engine.LiveSeen);
        Assert.Null(fixture.Diagram.LiveCurves);
        Assert.All(fixture.Timers.Timers.Where(timer => timer.Interval == ArchiViewer.Presentation.Replay.LiveCostCurves.RefreshInterval),
            timer => Assert.False(timer.IsRunning));
    }

    [Fact]
    public async Task NouvelleOptimisation_FermeLaRelecture()
    {
        using var fixture = Fixture();
        fixture.Load([PresentationFixture.Node(100, 100), PresentationFixture.Node(400, 100)]);
        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);
        fixture.Shell.Toolbox.ReplayOptimizationCommand.Execute(null);
        var first = fixture.Diagram.LastOptimization;

        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);

        Assert.False(fixture.Diagram.IsReplaying);
        Assert.NotSame(first, fixture.Diagram.LastOptimization);
    }

    [Fact]
    public async Task FermerLOnglet_OublieLaRelecture()
    {
        using var fixture = Fixture();
        fixture.Load([PresentationFixture.Node(100, 100), PresentationFixture.Node(400, 100)]);
        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);
        var diagram = fixture.Diagram;
        fixture.Shell.Toolbox.ReplayOptimizationCommand.Execute(null);
        var session = diagram.Replay!;

        diagram.Release();

        Assert.False(diagram.IsReplaying);
        Assert.Null(diagram.LastOptimization);
        Assert.True(session.Diagram.IsReleased);
    }

    [Fact]
    public async Task MoteurSansEnregistrement_RienARejouer()
    {
        using var fixture = new PresentationFixture(services =>
            services.TryAddEnumerable(ServiceDescriptor.Singleton<ILayoutEngine, ShiftLayoutEngine>()));
        fixture.Load([PresentationFixture.Node(100, 100), PresentationFixture.Node(400, 100)]);

        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);

        Assert.Null(fixture.Diagram.LastOptimization);
        Assert.False(fixture.Shell.Toolbox.ReplayOptimizationCommand.CanExecute(null));
    }
}
