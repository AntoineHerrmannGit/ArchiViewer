using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Toolbox;
using ArchiViewer.ShapeLibrary.Icons;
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
        Assert.Equal(["Formes de base", "Infrastructure", "Clients", "Sécurité et suivi", "Structure de code", "Décisions et pipelines"], Libraries.Groups.Select(group => group.Name));
    }

    [Fact]
    public void FormesDeBaseDepliees_AutresRepliees_DepliesParLaRecherche()
    {
        Assert.Equal([true, false, false, false, false, false], Libraries.Groups.Select(group => group.IsExpanded));

        Libraries.Groups[0].IsExpanded = false;
        Libraries.Groups[2].IsExpanded = true;
        Libraries.SearchText = "e";
        Assert.All(Libraries.Groups, group => Assert.True(group.IsExpanded));

        Libraries.SearchText = "";
        Assert.Equal([false, false, true, false, false, false], Libraries.Groups.Select(group => group.IsExpanded));
    }

    [Fact]
    public void Recherche_FiltreLesModelesEtLesBibliotheques()
    {
        Libraries.SearchText = "donnees";
        Assert.Equal(["Formes de base", "Infrastructure", "Structure de code", "Décisions et pipelines"], Libraries.Groups.Select(group => group.Name));
        Assert.Equal(["Parallélogramme", "Cylindre"], Libraries.Groups[0].Items.Select(item => item.Name));
        Assert.Equal(["Base de données"], Libraries.Groups[1].Items.Select(item => item.Name));
        Assert.Equal(["Record", "Attribut"], Libraries.Groups[2].Items.Select(item => item.Name));
        Assert.Equal(["Entrée / Sortie"], Libraries.Groups[3].Items.Select(item => item.Name));

        Libraries.SearchText = "base";
        Assert.Equal(["Cylindre"], Libraries.Groups[0].Items.Select(item => item.Name));
        Assert.Equal(["Base de données"], Libraries.Groups[1].Items.Select(item => item.Name));

        Libraries.SearchText = "infra";
        Assert.Equal(["Infrastructure"], Libraries.Groups.Select(group => group.Name));

        Libraries.SearchText = "zzz";
        Assert.Empty(Libraries.Groups);
        Assert.True(Libraries.HasNoMatch);

        Libraries.SearchText = "";
        Assert.Equal(6, Libraries.Groups.Count);
        Assert.False(Libraries.HasNoMatch);
    }

    [Fact]
    public void Recherche_TrouveLesFormesDeBase()
    {
        Libraries.SearchText = "decision";
        Assert.Equal(["Formes de base", "Décisions et pipelines"], Libraries.Groups.Select(group => group.Name));
        Assert.Equal(["Losange"], Libraries.Groups[0].Items.Select(item => item.Name));
        Assert.Equal(["Décision"], Libraries.Groups[1].Items.Select(item => item.Name));
    }

    [Fact]
    public void Clic_SurUneFormeDeBase_AjouteLaFormeTitreeDuNomDeLaTuile()
    {
        _fixture.Shell.Diagram.ShowDocument(new());
        Item("Note").AddCommand.Execute(null);

        var node = Assert.Single(_fixture.Diagram.Editor.Document.Nodes);
        Assert.Equal((DiagramShapeKind.Note, "Note", "Texte de la note"), (node.Shape, node.Title, node.Body));
        Assert.Equal("Forme ajoutée : Note", _fixture.Status);
    }

    [Fact]
    public void Clic_AjouteUneIconeEtLaSelectionne()
    {
        _fixture.Shell.Diagram.ShowDocument(new());
        Item("Base de données").AddCommand.Execute(null);

        var node = Assert.Single(_fixture.Diagram.Editor.Document.Nodes);
        Assert.Equal("Base de données", node.Title);
        Assert.Equal(DiagramShapeKind.Icon, node.Shape);
        Assert.Equal(ShapeIcons.Database, node.Icon);
        Assert.Null(node.ImageData);
        // Logo 66 (120 × 0,55), marges 4, espace 6, titre sur une ligne de 19.
        Assert.Equal(4 + 66 + 6 + 19 + 4, node.Height);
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
        Assert.Equal((600 - 60d, 400 - node.Height / 2), (node.X, node.Y));
    }

    public void Dispose() => _fixture.Dispose();
}
