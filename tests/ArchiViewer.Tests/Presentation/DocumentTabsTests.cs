using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Presentation.Settings;
using ArchiViewer.Settings;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Presentation;

/// <summary>Plusieurs diagrammes ouverts, chacun dans son onglet.</summary>
public sealed class DocumentTabsTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    private string CopyOfDemo(string name)
    {
        var path = _fixture.Directory.File(name);
        File.Copy(TestServices.DemoPath, path);
        return path;
    }

    [Fact]
    public void Demarrage_UnOngletSurLAccueil()
    {
        var document = Assert.Single(_fixture.Shell.Documents);
        Assert.Same(document, _fixture.Shell.ActiveDocument);
        Assert.True(document.IsActive);
        Assert.True(document.ShowsStartPage);
        Assert.True(_fixture.Shell.IsStartPageActive);
        Assert.Equal("Accueil", document.TabTitle);
    }

    [Fact]
    public void Nouveau_OuvreUnOngletSansToucherAuxAutres()
    {
        var first = _fixture.Shell.ActiveDocument;
        first.Diagram.AddShape(DiagramShapeKind.Rectangle);

        _fixture.Shell.NewCommand.Execute(null);

        Assert.Equal(2, _fixture.Shell.Documents.Count);
        Assert.NotSame(first, _fixture.Shell.ActiveDocument);
        Assert.False(first.IsActive);
        Assert.Single(first.Diagram.Editor.Document.Nodes);
        Assert.Empty(_fixture.Diagram.Editor.Document.Nodes);
        Assert.NotSame(first.Diagram.Editor, _fixture.Diagram.Editor);
        Assert.Empty(_fixture.Dialogs.Confirmations);
        Assert.False(first.ShowsStartPage);
        Assert.True(_fixture.Shell.ActiveDocument.ShowsStartPage);
        Assert.Equal("Nouvel onglet", _fixture.Status);
    }

    [Fact]
    public void Ouvrir_RemplaceLOngletNeufResteVide()
    {
        _fixture.Dialogs.OpenResults.Enqueue(TestServices.DemoPath);

        _fixture.Shell.OpenCommand.Execute(null);

        var document = Assert.Single(_fixture.Shell.Documents);
        Assert.Equal("Demo-Plateforme-Reservation", document.Title);
        Assert.Equal(TestServices.DemoPath, document.ToolTip);
    }

    [Fact]
    public void Ouvrir_AjouteUnOngletApresLOngletActifSiCeluiCiEstModifie()
    {
        var first = _fixture.Shell.ActiveDocument;
        first.Diagram.AddShape(DiagramShapeKind.Rectangle);
        _fixture.Dialogs.OpenResults.Enqueue(TestServices.DemoPath);

        _fixture.Shell.OpenCommand.Execute(null);

        Assert.Equal(2, _fixture.Shell.Documents.Count);
        Assert.Same(first, _fixture.Shell.Documents[0]);
        Assert.Single(first.Diagram.Editor.Document.Nodes);
        Assert.Equal("Demo-Plateforme-Reservation", _fixture.Shell.ActiveDocument.Title);
        Assert.Empty(_fixture.Dialogs.Confirmations);
    }

    [Fact]
    public void Ouvrir_FichierDejaOuvert_AfficheSonOnglet()
    {
        var path = CopyOfDemo("Autre.json");
        _fixture.Dialogs.OpenResults.Enqueue(path);
        _fixture.Shell.OpenCommand.Execute(null);
        var opened = _fixture.Shell.ActiveDocument;
        _fixture.Shell.NewCommand.Execute(null);

        _fixture.Dialogs.OpenResults.Enqueue(path.ToUpperInvariant());
        _fixture.Shell.OpenCommand.Execute(null);

        Assert.Equal(2, _fixture.Shell.Documents.Count);
        Assert.Same(opened, _fixture.Shell.ActiveDocument);
        Assert.Equal("Déjà ouvert : AUTRE.JSON", _fixture.Status);
    }

    [Fact]
    public void Modification_AjouteUnAsteriskeAuTitreDeLOnglet()
    {
        var document = _fixture.Shell.ActiveDocument;
        var notified = new List<string?>();
        document.PropertyChanged += (_, e) => notified.Add(e.PropertyName);

        document.Diagram.AddShape(DiagramShapeKind.Rectangle);

        Assert.True(document.IsDirty);
        Assert.Equal("Diagramme sans titre*", document.TabTitle);
        Assert.Contains(nameof(document.TabTitle), notified);
    }

    [Fact]
    public void Historique_PropreAChaqueOnglet()
    {
        var shell = _fixture.Shell;
        var first = shell.ActiveDocument;
        first.Diagram.AddShape(DiagramShapeKind.Rectangle);
        shell.NewCommand.Execute(null);

        Assert.False(shell.UndoCommand.CanExecute(null));

        shell.ActiveDocument = first;
        Assert.True(shell.UndoCommand.CanExecute(null));
        shell.UndoCommand.Execute(null);
        Assert.Empty(first.Diagram.Editor.Document.Nodes);
        Assert.Equal(2, shell.Documents.Count);
    }

    [Fact]
    public void ChangerDOnglet_LesPanneauxSuiventLOngletActif()
    {
        var shell = _fixture.Shell;
        var first = shell.ActiveDocument;
        shell.NewCommand.Execute(null);
        var changed = new List<string?>();
        shell.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        shell.ActiveDocument = first;

        Assert.Same(first.Diagram, shell.Diagram);
        Assert.Same(first.Properties, shell.Properties);
        Assert.Same(first.Toolbox, shell.Toolbox);
        Assert.Contains(nameof(shell.Diagram), changed);
        Assert.Contains(nameof(shell.Properties), changed);
        Assert.Contains(nameof(shell.Toolbox), changed);
        Assert.Contains(nameof(shell.DocumentTitle), changed);
    }

    [Fact]
    public void OngletSuivantEtPrecedent_Bouclent()
    {
        var shell = _fixture.Shell;
        var first = shell.ActiveDocument;
        shell.NewCommand.Execute(null);
        var second = shell.ActiveDocument;

        shell.NextDocumentCommand.Execute(null);
        Assert.Same(first, shell.ActiveDocument);
        shell.PreviousDocumentCommand.Execute(null);
        Assert.Same(second, shell.ActiveDocument);
    }

    [Fact]
    public void Fermer_DemandeConfirmationSiModifie()
    {
        var shell = _fixture.Shell;
        shell.Diagram.AddShape(DiagramShapeKind.Rectangle);
        shell.NewCommand.Execute(null);
        var modified = shell.Documents[0];
        _fixture.Dialogs.ConfirmResult = false;

        modified.CloseCommand.Execute(null);
        Assert.Equal(2, shell.Documents.Count);
        Assert.Equal(["Fermer « Diagramme sans titre » sans enregistrer les modifications ?"], _fixture.Dialogs.Confirmations);

        _fixture.Dialogs.ConfirmResult = true;
        modified.CloseCommand.Execute(null);
        Assert.DoesNotContain(modified, shell.Documents);
        Assert.Equal("Fermé : Diagramme sans titre", _fixture.Status);
    }

    [Fact]
    public void Fermer_OngletActif_ActiveLeVoisin()
    {
        var shell = _fixture.Shell;
        var first = shell.ActiveDocument;
        shell.NewCommand.Execute(null);
        shell.NewCommand.Execute(null);
        var third = shell.ActiveDocument;
        shell.ActiveDocument = shell.Documents[1];

        shell.CloseCommand.Execute(null);

        Assert.Equal([first, third], shell.Documents);
        Assert.Same(third, shell.ActiveDocument);
        Assert.True(third.IsActive);
    }

    [Fact]
    public void Fermer_DernierOnglet_LaisseUnDiagrammeVide()
    {
        var shell = _fixture.Shell;
        var only = shell.ActiveDocument;

        shell.CloseCommand.Execute(null);

        var document = Assert.Single(shell.Documents);
        Assert.NotSame(only, document);
        Assert.Same(document, shell.ActiveDocument);
        Assert.Empty(document.Diagram.Editor.Document.Nodes);
    }

    [Fact]
    public void Fermer_LePanneauDeLOngletFermeNeSuitPlusLApparence()
    {
        var shell = _fixture.Shell;
        shell.NewCommand.Execute(null);
        var closed = shell.ActiveDocument;
        closed.Diagram.AddShape(DiagramShapeKind.Rectangle);
        var node = closed.Diagram.Nodes.Single();
        _fixture.Dialogs.ConfirmResult = true;
        shell.CloseCommand.Execute(null);
        var refreshed = false;
        node.PropertyChanged += (_, _) => refreshed = true;

        shell.Appearance.DiagramFontFamily = "Arial";

        Assert.False(refreshed);
    }

    [Fact]
    public void OngletsOuverts_MemorisesPuisRouvertsAuDemarrage()
    {
        var first = CopyOfDemo("Premier.json");
        var second = CopyOfDemo("Second.json");
        _fixture.Dialogs.OpenResults.Enqueue(first);
        _fixture.Shell.OpenCommand.Execute(null);
        _fixture.Dialogs.OpenResults.Enqueue(second);
        _fixture.Shell.OpenCommand.Execute(null);
        _fixture.Shell.ActiveDocument = _fixture.Shell.Documents[0];
        _fixture.Shell.Shutdown();

        var saved = _fixture.SettingsStore.Load();
        Assert.Equal([first, second], saved.OpenTabs.Select(tab => tab.Path));
        Assert.Equal(0, saved.ActiveTabIndex);
        Assert.Equal(first, saved.LastDocumentPath);

        using var restarted = new PresentationFixture();
        restarted.SettingsStore.Save(saved);
        restarted.Shell.Initialize();
        Assert.Equal(["Premier", "Second"], restarted.Shell.Documents.Select(document => document.Title));
        Assert.Equal(first, restarted.Shell.CurrentFile);
    }

    [Fact]
    public void OngletsOuverts_FermerUnOngletLeRetireDesParametres()
    {
        var first = CopyOfDemo("Premier.json");
        var second = CopyOfDemo("Second.json");
        _fixture.Dialogs.OpenResults.Enqueue(first);
        _fixture.Shell.OpenCommand.Execute(null);
        _fixture.Dialogs.OpenResults.Enqueue(second);
        _fixture.Shell.OpenCommand.Execute(null);

        _fixture.Shell.CloseCommand.Execute(null);

        var saved = _fixture.SettingsStore.Load();
        Assert.Equal([first], saved.OpenTabs.Select(tab => tab.Path));
        Assert.Equal(first, saved.LastDocumentPath);
    }

    [Fact]
    public void Demarrage_FichierDisparu_SignaleEtOuvreLesAutres()
    {
        var present = CopyOfDemo("Present.json");
        var missing = _fixture.Directory.File("Absent.json");
        _fixture.SettingsStore.Save(new UserSettings
        {
            OpenTabs = [RecentItem.ForDiagram(missing), RecentItem.ForDiagram(present)],
            ActiveTabIndex = 0
        });

        _fixture.Shell.Initialize();

        Assert.Single(_fixture.Dialogs.Errors);
        var document = Assert.Single(_fixture.Shell.Documents);
        Assert.Equal(present, document.FilePath);
        Assert.Equal([present], _fixture.SettingsStore.Load().OpenTabs.Select(tab => tab.Path));
    }

    [Fact]
    public void PositionDesOnglets_EnregistreeEtNotifiee()
    {
        var shell = _fixture.Shell;
        var changed = new List<string?>();
        shell.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        shell.SetTabPlacementCommand.Execute(DocumentTabPlacement.Left);

        Assert.Equal(DocumentTabPlacement.Left, shell.TabPlacement);
        Assert.Contains(nameof(shell.TabPlacement), changed);
        Assert.Equal(DocumentTabPlacement.Left, _fixture.SettingsStore.Load().TabPlacement);
        Assert.Equal("Onglets placés : à gauche", _fixture.Status);
    }

    [Fact]
    public void PositionDesOnglets_ChoisieDansLesParametres()
    {
        _fixture.Dialogs.SettingsHandler = settings =>
        {
            Assert.Equal(DocumentTabPlacement.Top, settings.TabPlacement?.Value);
            settings.TabPlacement = SettingsViewModel.TabPlacementOptions.Single(option => option.Value == DocumentTabPlacement.Right);
            return settings.TryAccept() is null;
        };

        _fixture.Shell.OpenSettingsCommand.Execute(null);

        Assert.Equal(DocumentTabPlacement.Right, _fixture.Shell.TabPlacement);
        Assert.Equal(DocumentTabPlacement.Right, _fixture.SettingsStore.Load().TabPlacement);
    }

    [Fact]
    public void Enregistrer_OngletIssuDUnFichier_EcritDansCeFichierSansDemander()
    {
        var path = CopyOfDemo("Source.json");
        _fixture.Dialogs.OpenResults.Enqueue(path);
        _fixture.Shell.OpenCommand.Execute(null);
        _fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);
        var nodes = _fixture.Diagram.Editor.Document.Nodes.Count;

        _fixture.Shell.SaveCommand.Execute(null);

        Assert.Empty(_fixture.Dialogs.SaveRequests);
        Assert.False(_fixture.Shell.ActiveDocument.IsDirty);
        Assert.Equal("Source", _fixture.Shell.ActiveDocument.TabTitle);
        Assert.Equal(nodes, TestServices.CreatePersistence().GetRequiredService<ArchiViewer.Persistence.Files.IDiagramFileService>().Load(path).Nodes.Count);
    }

    [Fact]
    public void Enregistrer_NouvelOnglet_DemandeLeFichier()
    {
        _fixture.Shell.NewCommand.Execute(null);
        Assert.False(_fixture.Shell.SaveCommand.CanExecute(null));
        _fixture.Shell.SaveCommand.Execute(null);
        Assert.Empty(_fixture.Dialogs.SaveRequests);

        _fixture.Shell.StartDrawing();
        var path = _fixture.Directory.File("Nouveau.json");
        _fixture.Dialogs.SaveResults.Enqueue(path);

        Assert.True(_fixture.Shell.SaveCommand.CanExecute(null));
        _fixture.Shell.SaveCommand.Execute(null);

        Assert.Single(_fixture.Dialogs.SaveRequests);
        Assert.True(File.Exists(path));
        Assert.Equal("Nouveau", _fixture.Shell.ActiveDocument.TabTitle);
    }
}
