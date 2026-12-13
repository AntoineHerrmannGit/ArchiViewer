using ArchiViewer.Analysis;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Presentation.Start;
using ArchiViewer.Settings;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Presentation;

/// <summary>Page d’accueil : tuiles, « Dessiner », fichiers récents.</summary>
public sealed class StartPageTests : IDisposable
{
    private readonly PresentationFixture _fixture = new(services => services.AddSingleton<ICodeAnalyzer>(new FakeCodeAnalyzer()));

    public void Dispose() => _fixture.Dispose();

    private string SaveDiagram(string name)
    {
        var path = _fixture.Directory.File(name);
        File.WriteAllText(path, TestServices.Serializer.Serialize(new DiagramDocument { Nodes = [new DiagramNode()] }));
        return path;
    }

    private IReadOnlyList<RecentItem> Recent => _fixture.SettingsStore.Load().RecentItems;

    [Fact]
    public void Tuiles_DessinerPuisAnalyser()
    {
        Assert.Equal(["Dessiner", "Analyser du code"], _fixture.Shell.StartPage.Actions.Select(action => action.Title));
        Assert.True(_fixture.Shell.AnalyzeCodeCommand.CanExecute(null));
    }

    [Fact]
    public void SansLangageDAnalyse_SeuleLaTuileDessinerEstProposee()
    {
        using var fixture = new PresentationFixture();
        Assert.Equal(["Dessiner"], fixture.Shell.StartPage.Actions.Select(action => action.Title));
        Assert.False(fixture.Shell.AnalyzeCodeCommand.CanExecute(null));
    }

    [Fact]
    public async Task Dessiner_AfficheLeCanevasVierge()
    {
        await _fixture.Shell.StartPage.Actions[0].Command.ExecuteAsync(null);

        Assert.False(_fixture.Shell.IsStartPageActive);
        Assert.Equal("Diagramme sans titre", _fixture.Shell.ActiveDocument.TabTitle);
        Assert.Equal("Nouveau diagramme", _fixture.Status);
        Assert.True(_fixture.Shell.ExportItems.All(item => item.Command.CanExecute(null)));
    }

    [Fact]
    public void Accueil_EnregistrerEtExporterDesactives()
    {
        Assert.False(_fixture.Shell.SaveCommand.CanExecute(null));
        Assert.All(_fixture.Shell.ExportItems, item => Assert.False(item.Command.CanExecute(null)));
    }

    [Fact]
    public void ContenuAjoute_QuitteLAccueil()
    {
        _fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);
        Assert.False(_fixture.Shell.IsStartPageActive);
    }

    [Fact]
    public void FermerLeDernierOnglet_RouvreLAccueil()
    {
        _fixture.Shell.StartDrawing();
        _fixture.Shell.Close(_fixture.Shell.ActiveDocument);

        Assert.True(Assert.Single(_fixture.Shell.Documents).ShowsStartPage);
    }

    [Fact]
    public void OuvrirEtEnregistrer_AlimententLesRecents()
    {
        var first = SaveDiagram("premier.json");
        _fixture.Dialogs.OpenResults.Enqueue(first);
        _fixture.Shell.Open();

        _fixture.Shell.New();
        _fixture.Shell.StartDrawing();
        var second = _fixture.Directory.File("second.json");
        _fixture.Dialogs.SaveResults.Enqueue(second);
        _fixture.Shell.Save();

        Assert.Equal([second, first], Recent.Select(item => item.Path));
        Assert.All(Recent, item => Assert.Equal(RecentItemKind.Diagram, item.Kind));
        Assert.Equal(["second.json", "premier.json"], _fixture.Shell.StartPage.RecentItems.Select(item => item.Name));
        Assert.Equal("Diagramme", _fixture.Shell.StartPage.RecentItems[0].KindLabel);
        Assert.Equal(_fixture.Directory.Path, _fixture.Shell.StartPage.RecentItems[0].Location);
    }

    [Fact]
    public async Task OuvrirUnRecent_OuvreLeDiagrammeDansLOngletDAccueil()
    {
        var path = SaveDiagram("plan.json");
        _fixture.Dialogs.OpenResults.Enqueue(path);
        _fixture.Shell.Open();
        _fixture.Shell.Close(_fixture.Shell.ActiveDocument);

        await _fixture.Shell.StartPage.RecentItems[0].OpenCommand.ExecuteAsync(null);

        var document = Assert.Single(_fixture.Shell.Documents);
        Assert.Equal(path, document.FilePath);
        Assert.False(document.ShowsStartPage);
    }

    [Fact]
    public async Task RecentIntrouvable_ProposeDeLeRetirer()
    {
        var path = SaveDiagram("disparu.json");
        _fixture.Dialogs.OpenResults.Enqueue(path);
        _fixture.Shell.Open();
        _fixture.Shell.Close(_fixture.Shell.ActiveDocument);
        File.Delete(path);

        await _fixture.Shell.StartPage.RecentItems[0].OpenCommand.ExecuteAsync(null);

        Assert.Equal([$"Le diagramme « {path} » est introuvable.\n\nLe retirer de la liste des fichiers récents ?"], _fixture.Dialogs.Confirmations);
        Assert.Empty(Recent);
        Assert.Empty(_fixture.Shell.StartPage.RecentItems);
        Assert.False(_fixture.Shell.StartPage.HasRecentItems);
    }

    [Fact]
    public void Supprimer_RetireDeLaListeSansToucherAuFichier()
    {
        var path = SaveDiagram("garde.json");
        _fixture.Dialogs.OpenResults.Enqueue(path);
        _fixture.Shell.Open();

        _fixture.Shell.StartPage.RecentItems[0].RemoveCommand.Execute(null);

        Assert.Empty(Recent);
        Assert.True(File.Exists(path));
        Assert.Equal("Retiré des fichiers récents : garde.json", _fixture.Status);
        Assert.Equal("Supprimer de la liste", StartPageViewModel.RemoveLabel);
    }

    [Fact]
    public void Demarrage_RouvrirLesOnglets_NeChangePasLOrdreDesRecents()
    {
        var (a, b) = (SaveDiagram("a.json"), SaveDiagram("b.json"));
        _fixture.SettingsStore.Save(new UserSettings
        {
            OpenTabs = [RecentItem.ForDiagram(b)],
            RecentItems = [RecentItem.ForDiagram(a), RecentItem.ForDiagram(b)]
        });

        _fixture.Shell.Initialize();

        Assert.Equal(b, _fixture.Shell.ActiveDocument.FilePath);
        Assert.Equal([a, b], Recent.Select(item => item.Path));
        Assert.Equal(["a.json", "b.json"], _fixture.Shell.StartPage.RecentItems.Select(item => item.Name));
    }
}
