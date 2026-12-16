using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Layout;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Presentation;

public sealed class ImportTests : IDisposable
{
    private readonly PresentationFixture _fixture = new(services => services.AddLayoutEngine<ShiftLayoutEngine>());

    public void Dispose() => _fixture.Dispose();

    private string Write(string name, string content)
    {
        var path = _fixture.Directory.File(name);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void Menu_UneEntreeParFormat()
    {
        Assert.Equal(["Depuis _JSON…", "Depuis _DOT…", "Depuis _GraphML…", "Depuis _CSV…"],
            _fixture.Shell.ImportItems.Select(item => item.Header));
    }

    [Fact]
    public async Task Import_OuvreUnOngletNonEnregistre_TitreDuFichier_EtOptimise()
    {
        _fixture.Dialogs.OpenResults.Enqueue(Write("services.dot", "digraph { web -> api -> db; web -> cache }"));
        var shell = _fixture.Shell;

        await shell.ImportAsync(GetImporter("dot"));

        var document = Assert.Single(shell.Documents);
        Assert.Equal("services", document.Diagram.Editor.Document.Title);
        Assert.Null(document.FilePath);
        Assert.Equal("services*", document.TabTitle);
        Assert.True(document.IsDirty);
        Assert.False(document.ShowsStartPage);
        Assert.Equal(4, document.Diagram.Editor.Document.Nodes.Count);
        Assert.StartsWith("Import DOT : services.dot — ", _fixture.Status);
        Assert.StartsWith("Graphviz DOT (*.dot;*.gv)|*.dot;*.gv|", _fixture.Dialogs.OpenFileFilters.Single());
    }

    [Fact]
    public async Task Import_AvecPositions_NOptimisePas_EtGardeLOngletModifie()
    {
        _fixture.Diagram.AddShape(DiagramShapeKind.Rectangle);
        _fixture.Dialogs.OpenResults.Enqueue(Write("t.csv", "type;id;title;x;y\nforme;a;A;10;10\nforme;b;B;300;10\n"));

        await _fixture.Shell.ImportAsync(GetImporter("csv"));

        Assert.Equal(2, _fixture.Shell.Documents.Count);
        Assert.Equal(_fixture.Shell.Documents[1], _fixture.Shell.ActiveDocument);
        Assert.Equal("Import CSV : t.csv", _fixture.Status);
        Assert.Equal((10d, 10d), (_fixture.Diagram.Editor.Document.Nodes[0].X, _fixture.Diagram.Editor.Document.Nodes[0].Y));
        Assert.True(_fixture.Shell.ActiveDocument.IsDirty);
    }

    [Fact]
    public async Task Import_FichierIllisible_AfficheLErreur_SansOuvrirDOnglet()
    {
        _fixture.Dialogs.OpenResults.Enqueue(Write("faux.dot", "digraph { a -> }"));

        await _fixture.Shell.ImportAsync(GetImporter("dot"));

        Assert.Equal("Impossible d’importer ce fichier DOT : ligne 1 : nœud attendu (trouvé « } »).", Assert.Single(_fixture.Dialogs.Errors));
        Assert.True(Assert.Single(_fixture.Shell.Documents).ShowsStartPage);
    }

    [Fact]
    public async Task Import_DiagrammeInvalide_EstRefuse()
    {
        // Diagramme de dépendances avec un cycle : refusé par le validateur.
        _fixture.Dialogs.OpenResults.Enqueue(Write("cycle.csv", "type;title;kind;source;target\ndiagramme;D;Dependencies;;\nlien;;;A;B\nlien;;;B;A\n"));

        await _fixture.Shell.ImportAsync(GetImporter("csv"));

        Assert.StartsWith("Impossible d’importer ce fichier CSV : ", Assert.Single(_fixture.Dialogs.Errors));
    }

    [Fact]
    public async Task Import_Annule_NeFaitRien()
    {
        await _fixture.Shell.ImportAsync(GetImporter("json"));

        Assert.Single(_fixture.Shell.Documents);
        Assert.Empty(_fixture.Dialogs.Errors);
    }

    private ArchiViewer.Persistence.Import.IDiagramImporter GetImporter(string id) =>
        _fixture.Importers.Get(id);
}
