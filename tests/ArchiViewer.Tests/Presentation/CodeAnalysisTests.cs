using ArchiViewer.Analysis;
using ArchiViewer.Analysis.DotNet;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Presentation.CodeAnalysis;
using ArchiViewer.Presentation.Start;
using ArchiViewer.Settings;
using ArchiViewer.Tests.Analysis;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Presentation;

/// <summary>Analyse du code depuis l’interface : dialogue, onglet, bilan, récents et reprise.</summary>
public sealed class CodeAnalysisTests : IDisposable
{
    private readonly FakeCodeAnalyzer _analyzer = new();
    private readonly PresentationFixture _fixture;
    private readonly string _source;

    public CodeAnalysisTests()
    {
        _fixture = new PresentationFixture(services =>
        {
            services.AddSingleton<ICodeAnalyzer>(_analyzer);
            services.AddArchiViewerPhysicsLayout();
        });
        _source = _fixture.Directory.File("Exemple.faux");
        File.WriteAllText(_source, "source");
    }

    public void Dispose() => _fixture.Dispose();

    private IReadOnlyList<RecentItem> Recent => _fixture.SettingsStore.Load().RecentItems;

    private string SnapshotPath(Guid id) => Path.Combine(_fixture.Directory.Path, AnalysisSnapshotStore.FolderName, $"{id:N}.json");

    /// <summary>Le dialogue choisit la source, les options et l’optimisation, puis lance l’analyse.</summary>
    private void Answer(string source, bool optimize = false, Action<AnalysisDialogViewModel>? configure = null) =>
        _fixture.Dialogs.AnalysisHandler = dialog =>
        {
            dialog.SourcePath = source;
            dialog.OptimizeAfterAnalysis = optimize;
            configure?.Invoke(dialog);
            return dialog.TryAccept() is null;
        };

    private async Task AnalyzeAsync(string? source = null, bool optimize = false)
    {
        Answer(source ?? _source, optimize);
        await _fixture.Shell.AnalyzeCodeAsync();
    }

    [Fact]
    public async Task Analyser_LeDiagrammeRemplaceLAccueilDuMemeOnglet()
    {
        await _fixture.Shell.StartPage.Actions[1].Command.ExecuteAsync(null);
        Assert.Empty(_analyzer.Requests);

        await AnalyzeAsync();

        var document = Assert.Single(_fixture.Shell.Documents);
        Assert.False(document.ShowsStartPage);
        Assert.Equal("Exemple", document.TabTitle);
        Assert.Equal(_source, document.ToolTip);
        Assert.Null(document.FilePath);
        Assert.False(document.IsDirty);
        Assert.Equal(2, document.Diagram.Editor.Document.Nodes.Count);
        Assert.Equal("Analyse terminée : 2 éléments", _fixture.Status);
        Assert.False(_fixture.Diagram.Status.HasDetails);
        Assert.Equal((_source, "true", "haut"), (_analyzer.Requests[0].Path, _analyzer.Requests[0].Options["detail"], _analyzer.Requests[0].Options["niveau"]));
    }

    [Fact]
    public async Task Analyser_MemoriseLesOptionsEtLeDernierEtat()
    {
        Answer(_source, configure: dialog =>
        {
            ((ToggleOptionViewModel)dialog.Options[0]).IsChecked = false;
            ((ChoiceOptionViewModel)dialog.Options[1]).Choices[1].IsSelected = true;
        });

        await _fixture.Shell.AnalyzeCodeAsync();

        var settings = _fixture.SettingsStore.Load();
        Assert.Equal("faux", settings.LastAnalyzerId);
        Assert.False(settings.OptimizeAfterAnalysis);
        Assert.Equal(new Dictionary<string, string> { ["detail"] = "false", ["niveau"] = "bas" }, settings.AnalysisOptions["faux"]);
        var recent = Assert.Single(settings.RecentItems);
        Assert.Equal((RecentItemKind.Analysis, _source, "faux"), (recent.Kind, recent.Path, recent.AnalyzerId));
        Assert.Equal(settings.AnalysisOptions["faux"], recent.Options);
        Assert.True(File.Exists(SnapshotPath(recent.SnapshotId!.Value)));
        Assert.Equal("Analyse Faux", _fixture.Shell.StartPage.RecentItems[0].KindLabel);
        Assert.Equal("⌕", _fixture.Shell.StartPage.RecentItems[0].Icon);
    }

    [Fact]
    public async Task Analyser_AvecOptimisation_ResultatNonModifieEtAnnulable()
    {
        _analyzer.Handler = (_, _, _) =>
        {
            var result = FakeCodeAnalyzer.Result();
            result.Document.Nodes[1].Y = result.Document.Nodes[0].Y; // chevauchement à corriger
            return result;
        };

        await AnalyzeAsync(optimize: true);

        var document = _fixture.Shell.ActiveDocument;
        Assert.StartsWith("Analyse terminée : 2 éléments — Diagramme optimisé (", _fixture.Status);
        Assert.False(document.IsDirty);
        Assert.True(document.Diagram.Editor.CanUndo);
    }

    [Fact]
    public async Task Avertissements_ProposesDansLaBarreDEtat()
    {
        _analyzer.Handler = (_, _, _) => FakeCodeAnalyzer.Result(
            new AnalysisWarning(@"C:\Depot\A.csproj", "projet introuvable"),
            new AnalysisWarning(@"C:\Depot\B.csproj", "version introuvable pour X"));

        await AnalyzeAsync();
        _fixture.Shell.ShowStatusDetailsCommand.Execute(null);

        Assert.Equal("Analyse terminée : 2 éléments", _fixture.Status);
        Assert.Equal("2 avertissements", _fixture.Diagram.Status.DetailsLabel);
        Assert.Equal(
            ["Le diagramme a été construit malgré ces problèmes :\n\n• A.csproj : projet introuvable\n• B.csproj : version introuvable pour X"],
            _fixture.Dialogs.Warnings);

        _fixture.Diagram.Status.Message = "Autre chose";
        Assert.False(_fixture.Diagram.Status.HasDetails);
    }

    [Fact]
    public async Task Erreur_MessageEtRetourALAccueil()
    {
        _analyzer.Handler = (_, _, _) => throw new InvalidDataException("contenu illisible");

        await AnalyzeAsync();

        Assert.Equal(["Impossible d’analyser « Exemple.faux » : contenu illisible"], _fixture.Dialogs.Errors);
        var document = Assert.Single(_fixture.Shell.Documents);
        Assert.True(document.ShowsStartPage);
        Assert.Null(document.Analysis);
        Assert.Empty(Recent);
    }

    [Fact]
    public async Task Annuler_RetourALAccueil()
    {
        _analyzer.Handler = (_, _, token) =>
        {
            token.WaitHandle.WaitOne(TimeSpan.FromSeconds(10));
            token.ThrowIfCancellationRequested();
            return FakeCodeAnalyzer.Result();
        };
        Answer(_source);

        var analysis = _fixture.Shell.AnalyzeCodeAsync();
        Assert.True(_fixture.Diagram.IsBusy);
        Assert.Equal("Analyse de « Exemple.faux »…", _fixture.Diagram.BusyTitle);
        Assert.Equal("Exemple", _fixture.Shell.ActiveDocument.TabTitle);
        _fixture.Diagram.CancelBackgroundWork();
        await analysis;

        Assert.True(_fixture.Shell.ActiveDocument.ShowsStartPage);
        Assert.Equal("Analyse annulée : Exemple.faux", _fixture.Status);
        Assert.Empty(Recent);
    }

    [Fact]
    public async Task OngletOccupeParUnDiagramme_LAnalyseOuvreUnNouvelOnglet()
    {
        _fixture.Shell.StartDrawing();
        _fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);

        await AnalyzeAsync();

        Assert.Equal(2, _fixture.Shell.Documents.Count);
        Assert.Equal("Exemple", _fixture.Shell.ActiveDocument.Title);
        Assert.Same(_fixture.Shell.Documents[1], _fixture.Shell.ActiveDocument);
    }

    [Fact]
    public async Task FermerPuisRouvrir_RepriseALEtatDeLaFermetureSansReanalyser()
    {
        await AnalyzeAsync();
        var node = _fixture.Diagram.Editor.Document.Nodes[0];
        _fixture.Diagram.Editor.SetNodeTitle(node.Id, "Retouché");
        _fixture.Dialogs.ConfirmResult = true;
        _fixture.Shell.Close(_fixture.Shell.ActiveDocument);
        File.Delete(_source);

        await _fixture.Shell.StartPage.RecentItems[0].OpenCommand.ExecuteAsync(null);

        Assert.Single(_analyzer.Requests);
        var document = Assert.Single(_fixture.Shell.Documents);
        Assert.Equal("Retouché", document.Diagram.Editor.Document.Nodes[0].Title);
        Assert.Equal("Exemple", document.Title);
        Assert.NotNull(document.Analysis);
        Assert.Equal("Analyse reprise : Exemple.faux (état à la dernière fermeture)", _fixture.Status);
    }

    [Fact]
    public async Task RouvrirUneAnalyseDejaOuverte_AfficheSonOnglet()
    {
        await AnalyzeAsync();
        _fixture.Shell.New();

        await _fixture.Shell.StartPage.RecentItems[0].OpenCommand.ExecuteAsync(null);

        Assert.Equal(2, _fixture.Shell.Documents.Count);
        Assert.Same(_fixture.Shell.Documents[0], _fixture.Shell.ActiveDocument);
        Assert.Equal("Déjà ouvert : Exemple", _fixture.Status);
    }

    [Fact]
    public async Task EtatPerdu_LAnalyseEstRelanceeAvecLesMemesOptions()
    {
        await AnalyzeAsync();
        var recent = Assert.Single(Recent);
        _fixture.Shell.Close(_fixture.Shell.ActiveDocument);
        File.Delete(SnapshotPath(recent.SnapshotId!.Value));

        await _fixture.Shell.StartPage.RecentItems[0].OpenCommand.ExecuteAsync(null);

        Assert.Equal(2, _analyzer.Requests.Count);
        Assert.Equal(_analyzer.Requests[0].Options, _analyzer.Requests[1].Options);
        Assert.Equal(recent.SnapshotId, _fixture.Shell.ActiveDocument.Analysis!.SnapshotId);
    }

    [Fact]
    public async Task ReanalyserUneSourceOuverte_RemplaceApresConfirmation()
    {
        await AnalyzeAsync();
        var first = Assert.Single(Recent).SnapshotId!.Value;
        _fixture.Shell.New();

        await AnalyzeAsync();

        Assert.Equal(["« Exemple » est déjà ouvert. Remplacer son diagramme par une nouvelle analyse ?"], _fixture.Dialogs.Confirmations);
        Assert.Equal(2, _analyzer.Requests.Count);
        Assert.Same(_fixture.Shell.Documents[0], _fixture.Shell.ActiveDocument);
        var second = Assert.Single(Recent).SnapshotId!.Value;
        Assert.NotEqual(first, second);
        Assert.False(File.Exists(SnapshotPath(first)));
        Assert.True(File.Exists(SnapshotPath(second)));
    }

    [Fact]
    public async Task ReanalyserUneSourceOuverte_RefusGardeLOnglet()
    {
        await AnalyzeAsync();
        _fixture.Shell.New();
        _fixture.Dialogs.ConfirmResult = false;

        await AnalyzeAsync();

        Assert.Single(_analyzer.Requests);
        Assert.Equal("Déjà ouvert : Exemple", _fixture.Status);
    }

    [Fact]
    public async Task Enregistrer_LAnalyseDevientUnDiagrammeOrdinaire()
    {
        await AnalyzeAsync();
        var path = _fixture.Directory.File("Exemple.json");
        _fixture.Dialogs.SaveResults.Enqueue(path);

        _fixture.Shell.Save();

        var document = _fixture.Shell.ActiveDocument;
        Assert.Null(document.Analysis);
        Assert.Equal(path, document.FilePath);
        Assert.Equal([RecentItemKind.Diagram, RecentItemKind.Analysis], Recent.Select(item => item.Kind));
        Assert.True(File.Exists(SnapshotPath(Recent[1].SnapshotId!.Value)));
    }

    [Fact]
    public async Task Quitter_MemoriseLEtatDesAnalysesOuvertes()
    {
        await AnalyzeAsync();
        _fixture.Diagram.Editor.SetNodeTitle(_fixture.Diagram.Editor.Document.Nodes[0].Id, "Avant de quitter");

        _fixture.Shell.Shutdown();

        var snapshot = TestServices.Serializer.Deserialize(File.ReadAllText(SnapshotPath(Recent[0].SnapshotId!.Value)));
        Assert.Equal("Avant de quitter", snapshot.Nodes[0].Title);
    }

    [Fact]
    public async Task QuitterPuisDemarrer_RouvreLesOngletsDAnalyseDansLOrdre()
    {
        _fixture.Dialogs.OpenResults.Enqueue(TestServices.DemoPath);
        _fixture.Shell.OpenCommand.Execute(null);
        await AnalyzeAsync();
        _fixture.Diagram.Editor.SetNodeTitle(_fixture.Diagram.Editor.Document.Nodes[0].Id, "Avant de quitter");

        _fixture.Shell.Shutdown();

        var saved = _fixture.SettingsStore.Load();
        Assert.Equal([RecentItemKind.Diagram, RecentItemKind.Analysis], saved.OpenTabs.Select(tab => tab.Kind));
        Assert.Equal(1, saved.ActiveTabIndex);

        var analyzer = new FakeCodeAnalyzer();
        using var restarted = Restart(analyzer);
        restarted.Shell.Initialize();

        Assert.Empty(analyzer.Requests);
        Assert.Equal(2, restarted.Shell.Documents.Count);
        Assert.Equal(TestServices.DemoPath, restarted.Shell.Documents[0].FilePath);
        var analysis = restarted.Shell.Documents[1];
        Assert.Same(analysis, restarted.Shell.ActiveDocument);
        Assert.Equal(saved.OpenTabs[1].SnapshotId, analysis.Analysis?.SnapshotId);
        Assert.Equal("Avant de quitter", analysis.Diagram.Editor.Document.Nodes[0].Title);
        Assert.False(analysis.IsDirty);
        Assert.Equal("Analyse rouverte : Exemple.faux", restarted.Status);
    }

    [Fact]
    public void Demarrage_EtatDAnalysePerdu_OngletNonRouvert()
    {
        var tab = new RecentItem
        {
            Kind = RecentItemKind.Analysis,
            Path = _source,
            AnalyzerId = _analyzer.Id,
            SnapshotId = Guid.NewGuid()
        };
        _fixture.SettingsStore.Save(new UserSettings { OpenTabs = [tab], ActiveTabIndex = 0 });

        _fixture.Shell.Initialize();

        Assert.Empty(_analyzer.Requests);
        Assert.True(Assert.Single(_fixture.Shell.Documents).ShowsStartPage);
        Assert.Equal("Analyse non rouverte : Exemple.faux (état introuvable)", _fixture.Status);
        Assert.Empty(_fixture.SettingsStore.Load().OpenTabs);
    }

    /// <summary>Nouvelle session de l’application, avec les paramètres et les états d’analyse de celle-ci.</summary>
    private PresentationFixture Restart(FakeCodeAnalyzer analyzer)
    {
        var restarted = new PresentationFixture(services => services.AddSingleton<ICodeAnalyzer>(analyzer));
        File.Copy(_fixture.Directory.File("settings.json"), restarted.Directory.File("settings.json"));
        var snapshots = Path.Combine(_fixture.Directory.Path, AnalysisSnapshotStore.FolderName);
        var copies = Directory.CreateDirectory(Path.Combine(restarted.Directory.Path, AnalysisSnapshotStore.FolderName));
        foreach (var file in Directory.GetFiles(snapshots))
            File.Copy(file, Path.Combine(copies.FullName, Path.GetFileName(file)));
        return restarted;
    }

    [Fact]
    public async Task SupprimerUneAnalyseRecente_SupprimeSonEtat()
    {
        await AnalyzeAsync();
        var id = Recent[0].SnapshotId!.Value;
        _fixture.Shell.Close(_fixture.Shell.ActiveDocument);

        _fixture.Shell.StartPage.RecentItems[0].RemoveCommand.Execute(null);

        Assert.Empty(Recent);
        Assert.False(File.Exists(SnapshotPath(id)));
    }

    [Fact]
    public async Task SolutionDotNet_AnalyseeDeBoutEnBout()
    {
        using var fixture = new PresentationFixture(services => services.AddArchiViewerDotNetAnalysis());
        using var workspace = new SolutionWorkspace();
        var solution = workspace.Write("Boutique.slnx", """
            <Solution>
              <Project Path="Web/Web.csproj" />
              <Project Path="Coeur/Coeur.csproj" />
            </Solution>
            """);
        workspace.Write("Web/Web.csproj", SolutionWorkspace.SdkProject("""
            <ProjectReference Include="..\Coeur\Coeur.csproj" />
            <PackageReference Include="Serilog" Version="4.0.0" />
            <PackageReference Include="Absent" Version="$(Inconnue)" />
            """));
        workspace.Write("Coeur/Coeur.csproj", SolutionWorkspace.SdkProject());
        fixture.Dialogs.AnalysisHandler = dialog =>
        {
            dialog.SourcePath = solution;
            dialog.OptimizeAfterAnalysis = false;
            return dialog.TryAccept() is null;
        };

        await fixture.Shell.AnalyzeCodeAsync();

        Assert.Equal("Boutique", fixture.Shell.ActiveDocument.TabTitle);
        Assert.Equal("Analyse terminée : 2 projets, 2 paquets", fixture.Status);
        Assert.Equal("1 avertissement", fixture.Diagram.Status.DetailsLabel);
        Assert.Equal(DotNetSolutionAnalyzer.AnalyzerId, fixture.SettingsStore.Load().LastAnalyzerId);
    }
}
