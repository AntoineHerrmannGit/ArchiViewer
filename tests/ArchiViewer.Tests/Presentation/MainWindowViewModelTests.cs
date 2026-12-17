using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Layout;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Settings;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using static ArchiViewer.Tests.Support.PresentationFixture;

namespace ArchiViewer.Tests.Presentation;

public sealed class MainWindowViewModelTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Fact]
    public void MenuExporter_FormatsTextePuisImages()
    {
        using var fixture = new PresentationFixture(services => services.AddSingleton<IDiagramImageExporter, FakeImageExporter>());

        Assert.Equal(["Exporter en _JSON…", "Exporter en _DOT…", "Exporter en _GraphML…", "Exporter en _CSV…", "Exporter en _PNG…"], fixture.Shell.ExportItems.Select(item => item.Header));
    }

    [Fact]
    public void Enregistrer_DemandeUnFichier_NommeLeDocument_EtLeMemorise()
    {
        var shell = _fixture.Shell;
        _fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);
        var path = _fixture.Directory.File("Mon schéma.json");
        _fixture.Dialogs.SaveResults.Enqueue(path);

        shell.SaveCommand.Execute(null);

        Assert.True(File.Exists(path));
        Assert.Equal("Mon schéma", _fixture.Diagram.Editor.Document.Title);
        Assert.Equal("Mon schéma", shell.DocumentTitle);
        Assert.False(_fixture.Diagram.Editor.IsDirty);
        Assert.Equal("Enregistré : Mon schéma.json", _fixture.Status);
        Assert.Equal(path, _fixture.SettingsStore.Load().LastDocumentPath);

        shell.SaveCommand.Execute(null);
        Assert.Single(_fixture.Dialogs.SaveRequests);
    }

    [Fact]
    public void Ouvrir_ChargeLeFichierEtLeMemorise()
    {
        var shell = _fixture.Shell;
        _fixture.Dialogs.OpenResults.Enqueue(TestServices.DemoPath);

        shell.OpenCommand.Execute(null);

        Assert.NotEmpty(_fixture.Diagram.Editor.Document.Nodes);
        Assert.Equal(_fixture.Diagram.Editor.Document.Nodes.Count + _fixture.Diagram.Editor.Document.Edges.Count, _fixture.Diagram.Items.Count);
        Assert.Equal("Ouvert : Demo-Plateforme-Reservation.json", _fixture.Status);
        Assert.Equal("Demo-Plateforme-Reservation", shell.DocumentTitle);
        Assert.Equal(TestServices.DemoPath, _fixture.SettingsStore.Load().LastDocumentPath);
        Assert.False(shell.UndoCommand.CanExecute(null));
    }

    [Fact]
    public void Ouvrir_FichierInvalideSignale()
    {
        var path = _fixture.Directory.File("faux.json");
        File.WriteAllText(path, "{ pas du json");
        _fixture.Dialogs.OpenResults.Enqueue(path);

        _fixture.Shell.OpenCommand.Execute(null);

        var error = Assert.Single(_fixture.Dialogs.Errors);
        Assert.StartsWith("Impossible d’ouvrir ce diagramme : ", error, StringComparison.Ordinal);
        Assert.Null(_fixture.Shell.CurrentFile);
    }

    [Fact]
    public void Nouveau_OuvreUnOngletAuCanevasInitialEtDemandeLeRecentrage()
    {
        _fixture.Diagram.ExpandCanvas(new CanvasGrowth(0, 0, 1800, 0));
        var recentered = 0;

        _fixture.Shell.NewCommand.Execute(null);
        _fixture.Diagram.RecenterRequested += (_, _) => recentered++;
        _fixture.Diagram.RequestRecenter();

        Assert.Equal(2, _fixture.Shell.Documents.Count);
        Assert.Equal((1800, 1100), (_fixture.Diagram.CanvasWidth, _fixture.Diagram.CanvasHeight));
        Assert.Equal(1, recentered);
    }

    [Fact]
    public void ExportDot_EcritLeFichier()
    {
        var shell = _fixture.Shell;
        _fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);
        var path = _fixture.Directory.File("schema.dot");
        _fixture.Dialogs.SaveResults.Enqueue(path);

        shell.ExportItems.Single(item => item.Header.Contains("DOT", StringComparison.Ordinal)).Command.Execute(null);

        Assert.StartsWith("digraph", File.ReadAllText(path), StringComparison.Ordinal);
        Assert.Equal("Export DOT : schema.dot", _fixture.Status);
        Assert.Equal(("Graphviz DOT (*.dot)|*.dot", ".dot", "Diagramme sans titre"), _fixture.Dialogs.SaveRequests.Single());
    }

    [Fact]
    public void AnnulerRetablir_CommandesSuiventLHistorique()
    {
        var shell = _fixture.Shell;
        Assert.False(shell.UndoCommand.CanExecute(null));

        _fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);
        Assert.True(shell.UndoCommand.CanExecute(null));

        shell.UndoCommand.Execute(null);
        Assert.False(shell.UndoCommand.CanExecute(null));
        Assert.True(shell.RedoCommand.CanExecute(null));
    }

    [Fact]
    public void ModeSombre_BasculeSansEnregistrer()
    {
        _fixture.Shell.ToggleDarkModeCommand.Execute(null);

        Assert.True(_fixture.Shell.Appearance.IsDarkMode);
        Assert.Equal(AppTheme.Dark, _fixture.Theme.Applied.Last());
        Assert.Equal("Mode sombre activé", _fixture.Status);
        Assert.Equal(AppTheme.Light, _fixture.SettingsStore.Load().DefaultTheme);
    }

    [Fact]
    public void Demarrage_AppliqueLesParametresEtRouvreLeDernierDocument()
    {
        _fixture.SettingsStore.Save(new UserSettings
        {
            DefaultTheme = AppTheme.Dark,
            DiagramFontFamily = "Consolas",
            ShowCanvasGrid = false,
            LastDocumentPath = TestServices.DemoPath
        });

        _fixture.Shell.Initialize();

        Assert.True(_fixture.Shell.Appearance.IsDarkMode);
        Assert.Equal("Consolas", _fixture.Shell.Appearance.DiagramFontFamily);
        Assert.False(_fixture.Shell.Appearance.ShowCanvasGrid);
        Assert.Equal(TestServices.DemoPath, _fixture.Shell.CurrentFile);
    }

    [Fact]
    public void Demarrage_ParametresIllisibles_ValeursParDefautEtAvertissement()
    {
        File.WriteAllText(_fixture.Directory.File("settings.json"), "{ \"DefaultTheme\": \"dark\" }");

        _fixture.Shell.Initialize();

        var warning = Assert.Single(_fixture.Dialogs.Warnings);
        Assert.StartsWith("Impossible de lire les paramètres utilisateur. Les valeurs par défaut seront utilisées.", warning, StringComparison.Ordinal);
        Assert.False(_fixture.Shell.Appearance.IsDarkMode);
    }

    [Fact]
    public void Parametres_EnregistresPuisAppliques_ConserventLeDernierDocument()
    {
        _fixture.SettingsStore.Save(new UserSettings { LastDocumentPath = TestServices.DemoPath });
        _fixture.Shell.Initialize();
        _fixture.Dialogs.SettingsHandler = settings =>
        {
            settings.Theme = settings.ThemeOptionsDark();
            settings.DiagramFont = "Arial";
            return settings.TryAccept() is null;
        };

        _fixture.Shell.OpenSettingsCommand.Execute(null);

        var saved = _fixture.SettingsStore.Load();
        Assert.Equal((AppTheme.Dark, "Arial", TestServices.DemoPath), (saved.DefaultTheme, saved.DiagramFontFamily, saved.LastDocumentPath));
        Assert.Equal("Arial", _fixture.Shell.Appearance.DiagramFontFamily);
        Assert.Equal("Paramètres enregistrés", _fixture.Status);
    }

    [Fact]
    public void Parametres_PoliceInconnue_RemplaceeParSegoeUI()
    {
        var settings = new ArchiViewer.Presentation.Settings.SettingsViewModel(
            new UserSettings { ApplicationFontFamily = "Inexistante", DiagramFontFamily = "consolas" }, new FakeFontCatalog());

        Assert.Equal("Segoe UI", settings.ApplicationFont);
        Assert.Equal("Consolas", settings.DiagramFont);
        settings.DiagramFont = null;
        Assert.Equal("Sélectionnez un thème et les deux polices avant d’enregistrer.", settings.TryAccept());
    }

    [Fact]
    public void Optimiser_DesactiveSansMoteur()
    {
        Assert.Null(_fixture.Layouts.Default);
        Assert.False(_fixture.Shell.Toolbox.OptimizeCommand.CanExecute(null));
    }

    [Fact]
    public async Task Optimiser_AppliqueLeMoteurEnUneEntreeDHistorique()
    {
        using var fixture = new PresentationFixture(services => services.AddLayoutEngine<ShiftLayoutEngine>());
        fixture.Load([Node(100, 100), Node(400, 100)]);
        var command = fixture.Shell.Toolbox.OptimizeCommand;
        Assert.True(command.CanExecute(null));

        await command.ExecuteAsync(null);

        Assert.All(fixture.Diagram.Editor.Document.Nodes, node => Assert.Equal(500, node.Y));
        Assert.Equal("Diagramme optimisé — Ctrl+Z permet d’annuler", fixture.Status);
        fixture.Diagram.Undo();
        Assert.All(fixture.Diagram.Editor.Document.Nodes, node => Assert.Equal(100, node.Y));
    }

    [Fact]
    public async Task Optimiser_MoinsDeDeuxFormes()
    {
        using var fixture = new PresentationFixture(services => services.AddLayoutEngine<ShiftLayoutEngine>());
        fixture.Load([Node()]);

        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);

        Assert.Equal("Ajoutez au moins deux formes pour optimiser le diagramme", fixture.Status);
    }

    [Fact]
    public async Task Optimiser_AucuneAmelioration_NeModifieRien()
    {
        using var fixture = new PresentationFixture(services => services.AddLayoutEngine<NoImprovementEngine>());
        fixture.Load([Node(100, 100), Node(400, 100)]);

        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);

        Assert.Equal("Aucune meilleure disposition trouvée : le diagramme n’a pas été modifié", fixture.Status);
        Assert.False(fixture.Diagram.Editor.CanUndo);
    }

    [Fact]
    public void Optimiser_Bilan_CroisementsEtDefautsRestants()
    {
        Assert.Equal("Diagramme optimisé (croisements de liens : 4 → 1) — Ctrl+Z permet d’annuler",
            ArchiViewer.Presentation.Toolbox.LayoutCommand.Describe(new LayoutReport(true, 4, 1, 0, 0)));
        Assert.Equal("Diagramme optimisé (croisements de liens : 2 → 2) ; 1 chevauchement subsiste ; 3 liens passent encore sous une forme — Ctrl+Z permet d’annuler",
            ArchiViewer.Presentation.Toolbox.LayoutCommand.Describe(new LayoutReport(true, 2, 2, 1, 3)));
        Assert.Equal("Diagramme optimisé (croisements de liens : 4 → 6 ; chevauchements : 2 → 0 ; liens passant sous une forme : 35 → 0) — Ctrl+Z permet d’annuler",
            ArchiViewer.Presentation.Toolbox.LayoutCommand.Describe(new LayoutReport(true, 4, 6, 0, 0, OverlapsBefore: 2, EdgesThroughShapesBefore: 35)));
        Assert.Equal("Diagramme optimisé (croisements de liens : 3 → 3 ; liens trop près d’une forme : 5 → 1) — Ctrl+Z permet d’annuler",
            ArchiViewer.Presentation.Toolbox.LayoutCommand.Describe(new LayoutReport(true, 3, 3, 0, 0, EdgesNearShapesBefore: 5, EdgesNearShapesAfter: 1)));
        Assert.Equal("Diagramme optimisé (croisements de liens : 2 → 0 ; liens superposés : 18 → 0) — Ctrl+Z permet d’annuler",
            ArchiViewer.Presentation.Toolbox.LayoutCommand.Describe(new LayoutReport(true, 2, 0, 0, 0, SuperposedBefore: 18)));
        Assert.Equal("Diagramme optimisé (croisements de liens : 1 → 1) ; 2 paires de liens restent superposées — Ctrl+Z permet d’annuler",
            ArchiViewer.Presentation.Toolbox.LayoutCommand.Describe(new LayoutReport(true, 1, 1, 0, 0, SuperposedAfter: 2)));
    }

    [Fact]
    public void Optimiser_Avancement_EvolutionDesDefauts()
    {
        Assert.Equal(string.Empty,
            ArchiViewer.Presentation.Toolbox.LayoutCommand.DescribeProgress(new LayoutProgress(0.2)));
        Assert.Equal("Croisements de liens : 14 → 6",
            ArchiViewer.Presentation.Toolbox.LayoutCommand.DescribeProgress(
                new LayoutProgress(0.5, new LayoutFaults(0, 0, 14), new LayoutFaults(0, 0, 6))));
        Assert.Equal("Croisements de liens : 3 → 3 ; chevauchements : 2 → 0 ; liens sous une forme : 0 → 1",
            ArchiViewer.Presentation.Toolbox.LayoutCommand.DescribeProgress(
                new LayoutProgress(0.5, new LayoutFaults(2, 0, 3))
                {
                    Best = new LayoutFaults(0, 1, 3)
                }));
        Assert.Equal("Croisements de liens : 3 → 4 ; liens superposés : 5 → 0",
            ArchiViewer.Presentation.Toolbox.LayoutCommand.DescribeProgress(
                new LayoutProgress(0.5, new LayoutFaults(0, 0, 3, Superposed: 5)) { Best = new LayoutFaults(0, 0, 4) }));
    }

    [Fact]
    public async Task Optimiser_MoteurPhysique_AppliqueEnUneEntreeDHistorique()
    {
        using var fixture = new PresentationFixture(services => ArchiViewer.Layout.Physics.PhysicsLayoutServiceCollectionExtensions.AddArchiViewerPhysicsLayout(services));
        var a = Node(100, 100);
        var b = Node(130, 120);
        fixture.Load([a, b], [Edge(a, b)]);

        await fixture.Shell.Toolbox.OptimizeCommand.ExecuteAsync(null);

        Assert.Equal("Diagramme optimisé (croisements de liens : 0 → 0 ; chevauchements : 1 → 0) — Ctrl+Z permet d’annuler", fixture.Status);
        Assert.All(fixture.Diagram.Editor.Document.Nodes, node => Assert.True(node.X >= 0 && node.Y >= 0));
        fixture.Diagram.Undo();
        Assert.Equal((130.0, 120.0), (fixture.Diagram.Editor.Document.Nodes[1].X, fixture.Diagram.Editor.Document.Nodes[1].Y));
    }
}
