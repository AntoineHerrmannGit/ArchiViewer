using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Layout;
using ArchiViewer.Presentation.Toolbox;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using static ArchiViewer.Tests.Support.PresentationFixture;

namespace ArchiViewer.Tests.Presentation;

/// <summary>Optimisation en arrière-plan (diagramme occupé, annulation) et confirmation à la fermeture de l’application.</summary>
public sealed class BackgroundAndShutdownTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    private static PresentationFixture WithGate(GatedLayoutEngine gate) =>
        new(services => services.AddSingleton<ILayoutEngine>(gate));

    // ----- Optimisation en arrière-plan -----

    [Fact]
    public async Task Optimiser_PendantLeCalcul_DiagrammeOccupeMaisApplicationUtilisable()
    {
        using var gate = new GatedLayoutEngine();
        using var fixture = WithGate(gate);
        fixture.Load([Node(100, 100), Node(400, 100)]);
        fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);
        var diagram = fixture.Diagram;

        var optimization = fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);
        Assert.True(gate.Started.Wait(TimeSpan.FromSeconds(10)));

        Assert.True(diagram.IsBusy);
        Assert.False(diagram.IsEditable);
        Assert.Equal(LayoutCommand.BusyTitle, diagram.BusyTitle);
        // Ce moteur ne publie pas d’avancement : la barre reste indéterminée, sans détail.
        Assert.True(diagram.IsBusyProgressIndeterminate);
        Assert.False(diagram.HasBusyDetail);
        Assert.False(fixture.Shell.Toolbox.OptimizeCommand.CanExecute(null));
        Assert.False(fixture.Shell.UndoCommand.CanExecute(null));
        Assert.True(diagram.CancelBackgroundWorkCommand.CanExecute(null));

        // Le reste de l’application répond : on peut ouvrir un autre onglet et y travailler.
        fixture.Shell.NewCommand.Execute(null);
        fixture.Shell.Diagram.AddShape(DiagramShapeKind.Ellipse);
        Assert.Equal(2, fixture.Shell.Documents.Count);
        Assert.False(fixture.Shell.Diagram.IsBusy);

        gate.Release();
        await optimization;

        Assert.False(diagram.IsBusy);
        Assert.True(diagram.IsEditable);
        Assert.All(diagram.Editor.Document.Nodes, node => Assert.Equal(500, node.Y));
        diagram.Undo();
        Assert.Equal(3, diagram.Editor.Document.Nodes.Count);
        Assert.Contains(diagram.Editor.Document.Nodes, node => node.Y == 100);
    }

    [Fact]
    public async Task Optimiser_AvancementEtDefautsAffichesPendantLeCalcul()
    {
        using var gate = new GatedLayoutEngine
        {
            ProgressToReport = new LayoutProgress(0.4, new LayoutFaults(2, 3, 14), new LayoutFaults(0, 1, 6))
        };
        using var fixture = WithGate(gate);
        fixture.Load([Node(100, 100), Node(400, 100)]);
        var diagram = fixture.Diagram;

        var optimization = fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);
        Assert.True(gate.Started.Wait(TimeSpan.FromSeconds(10)));
        // L’avancement est relayé vers le fil qui a lancé le calcul : on attend qu’il soit appliqué.
        Assert.True(SpinWait.SpinUntil(() => !diagram.IsBusyProgressIndeterminate, TimeSpan.FromSeconds(10)));

        Assert.Equal(0.4, diagram.BusyFraction);
        Assert.True(diagram.HasBusyDetail);
        Assert.Equal("Croisements de liens : 14 → 6 ; chevauchements : 2 → 0 ; liens sous une forme : 3 → 1", diagram.BusyDetail);

        gate.Release();
        await optimization;
        Assert.False(diagram.IsBusy);
    }

    [Fact]
    public async Task Optimiser_Annule_DiagrammeInchange()
    {
        using var gate = new GatedLayoutEngine();
        using var fixture = WithGate(gate);
        fixture.Load([Node(100, 100), Node(400, 100)]);
        var diagram = fixture.Diagram;

        var optimization = fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);
        Assert.True(gate.Started.Wait(TimeSpan.FromSeconds(10)));
        diagram.CancelBackgroundWorkCommand.Execute(null);
        await optimization;

        Assert.False(diagram.IsBusy);
        Assert.All(diagram.Editor.Document.Nodes, node => Assert.Equal(100, node.Y));
        Assert.False(diagram.Editor.CanUndo);
        Assert.Equal("Optimisation annulée : le diagramme n’a pas été modifié", fixture.Status);
    }

    [Fact]
    public async Task Optimiser_OngletFermePendantLeCalcul_RienNEstApplique()
    {
        using var gate = new GatedLayoutEngine();
        using var fixture = WithGate(gate);
        fixture.Load([Node(100, 100), Node(400, 100)]);
        var document = fixture.Shell.ActiveDocument;

        var optimization = fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);
        Assert.True(gate.Started.Wait(TimeSpan.FromSeconds(10)));
        fixture.Shell.Close(document);
        await optimization;

        Assert.DoesNotContain(document, fixture.Shell.Documents);
        Assert.All(document.Diagram.Editor.Document.Nodes, node => Assert.Equal(100, node.Y));
        Assert.StartsWith("Fermé : ", fixture.Status, StringComparison.Ordinal);
    }

    // ----- Fermeture de l’application -----

    [Fact]
    public void Quitter_SansModification_AucuneQuestion()
    {
        Assert.True(_fixture.Shell.ConfirmShutdown());
        Assert.Empty(_fixture.Dialogs.YesNoCancelQuestions);
    }

    [Fact]
    public void Quitter_Annuler_ResteOuvert()
    {
        _fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);
        _fixture.Dialogs.YesNoCancelResult = null;

        Assert.False(_fixture.Shell.ConfirmShutdown());
        Assert.Equal(["Enregistrer les modifications de « Diagramme sans titre » avant de quitter ?"], _fixture.Dialogs.YesNoCancelQuestions);
    }

    [Fact]
    public void Quitter_Non_SansEnregistrer()
    {
        _fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);
        _fixture.Dialogs.YesNoCancelResult = false;

        Assert.True(_fixture.Shell.ConfirmShutdown());
        Assert.Empty(_fixture.Dialogs.SaveRequests);
    }

    [Fact]
    public void Quitter_Oui_EnregistreChaqueDiagrammeModifie()
    {
        var shell = _fixture.Shell;
        shell.Diagram.AddShape(DiagramShapeKind.Rectangle);
        shell.NewCommand.Execute(null);
        shell.NewCommand.Execute(null);
        shell.Diagram.AddShape(DiagramShapeKind.Ellipse);
        var first = _fixture.Directory.File("Premier.json");
        var second = _fixture.Directory.File("Second.json");
        _fixture.Dialogs.SaveResults.Enqueue(first);
        _fixture.Dialogs.SaveResults.Enqueue(second);
        _fixture.Dialogs.YesNoCancelResult = true;

        Assert.True(shell.ConfirmShutdown());

        Assert.Equal(
            "Enregistrer les modifications de ces diagrammes avant de quitter ?\n\n• Diagramme sans titre\n• Diagramme sans titre",
            Assert.Single(_fixture.Dialogs.YesNoCancelQuestions));
        Assert.True(File.Exists(first));
        Assert.True(File.Exists(second));
        Assert.All(shell.Documents, document => Assert.False(document.IsDirty));
    }

    [Fact]
    public void Quitter_Oui_EnregistrementAbandonne_ResteOuvert()
    {
        _fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);
        _fixture.Dialogs.YesNoCancelResult = true;

        Assert.False(_fixture.Shell.ConfirmShutdown());
        Assert.True(_fixture.Shell.ActiveDocument.IsDirty);
    }

    [Fact]
    public async Task Quitter_ArreteLesTraitementsEnCours()
    {
        using var gate = new GatedLayoutEngine();
        using var fixture = WithGate(gate);
        fixture.Load([Node(100, 100), Node(400, 100)]);
        var optimization = fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);
        Assert.True(gate.Started.Wait(TimeSpan.FromSeconds(10)));

        Assert.True(fixture.Shell.ConfirmShutdown());
        await optimization;

        Assert.False(fixture.Diagram.IsBusy);
    }
}
