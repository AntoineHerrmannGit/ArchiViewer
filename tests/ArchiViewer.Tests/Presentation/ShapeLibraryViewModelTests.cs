using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Toolbox;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Presentation;

public sealed class ShapeLibraryViewModelTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();

    private ShapeLibraryViewModel Libraries => _fixture.Shell.Toolbox.Libraries;

    private ShapeTemplateItemViewModel Item(string name) =>
        Libraries.Groups.SelectMany(group => group.Items).Single(item => item.Name == name);

    [Fact]
    public void ToutesLesBibliothequesSansRecherche()
    {
        Assert.True(Libraries.HasLibraries);
        Assert.False(Libraries.HasNoMatch);
        Assert.Equal(["Infrastructure", "Clients", "Sécurité et suivi"], Libraries.Groups.Select(group => group.Name));
    }

    [Fact]
    public void Recherche_FiltreLesModelesEtLesBibliotheques()
    {
        Libraries.SearchText = "donnees";
        var group = Assert.Single(Libraries.Groups);
        Assert.Equal("Infrastructure", group.Name);
        Assert.Equal(["Base de données"], group.Items.Select(item => item.Name));

        Libraries.SearchText = "zzz";
        Assert.Empty(Libraries.Groups);
        Assert.True(Libraries.HasNoMatch);

        Libraries.SearchText = "";
        Assert.Equal(3, Libraries.Groups.Count);
        Assert.False(Libraries.HasNoMatch);
    }

    [Fact]
    public void Clic_AjouteLaFormeAvecSonImageEtLaSelectionne()
    {
        _fixture.Shell.Diagram.ShowDocument(new());
        Item("Base de données").AddCommand.Execute(null);

        var node = Assert.Single(_fixture.Diagram.Editor.Document.Nodes);
        Assert.Equal("Base de données", node.Title);
        Assert.Equal("infrastructure.base-de-donnees", Assert.Single(_fixture.ShapeImages.Rendered).Id);
        Assert.NotNull(node.ImageData);
        Assert.Equal([node.Id], _fixture.Diagram.Selection.NodeIds);
        Assert.Equal("Forme ajoutée : Base de données", _fixture.Status);

        _fixture.Diagram.Undo();
        Assert.Empty(_fixture.Diagram.Editor.Document.Nodes);
    }

    [Fact]
    public void Depot_PoseLaFormeAuPointLache()
    {
        _fixture.Shell.Diagram.ShowDocument(new());
        Item("Utilisateur").AddTo(_fixture.Diagram, new Point2D(600, 400));

        var node = Assert.Single(_fixture.Diagram.Editor.Document.Nodes);
        Assert.Equal((600 - 90d, 400 - 65d), (node.X, node.Y));
    }

    [Fact]
    public void ImagePartageeEntreLesAjouts()
    {
        _fixture.Shell.Diagram.ShowDocument(new());
        Item("Cache").AddCommand.Execute(null);
        Item("Cache").AddCommand.Execute(null);

        var nodes = _fixture.Diagram.Editor.Document.Nodes;
        Assert.Same(nodes[0].ImageData, nodes[1].ImageData);
    }

    public void Dispose() => _fixture.Dispose();
}
