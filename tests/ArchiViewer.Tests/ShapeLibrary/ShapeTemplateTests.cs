using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.Tests.ShapeLibrary;

public sealed class ShapeTemplateTests
{
    private static readonly ShapeTemplate Database =
        new IconTemplate("infrastructure.base-de-donnees", "Base de données", ShapeIcons.Database, ColorEnum.Teal500, "bdd sql");

    [Fact]
    public void CreateNode_IconeSansCadre()
    {
        var node = Database.CreateNode();
        Assert.Equal("Base de données", node.Title);
        Assert.Equal(DiagramShapeKind.Icon, node.Shape);
        Assert.Equal(ShapeIcons.Database, node.Icon);
        Assert.Equal(120, node.Width);
        Assert.Equal((ColorEnum.Transparent, ColorEnum.Teal500), (node.FillColor, node.BorderColor));
        Assert.Null(node.ImageData);
        Assert.NotEqual(Database.CreateNode().Id, node.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("base")]
    [InlineData("DONNEES")]
    [InlineData("données base")]
    [InlineData("sql")]
    [InlineData("infra")]
    [InlineData("  Infrastructure ")]
    public void Matches_NomMotsClesEtBibliotheque(string search) =>
        Assert.True(Database.Matches(search, "Infrastructure"));

    [Theory]
    [InlineData("cache")]
    [InlineData("base cache")]
    [InlineData("structure")]
    public void Matches_ChaqueMotDoitFigurer(string search) =>
        Assert.False(Database.Matches(search, "Infrastructure"));

    [Theory]
    [InlineData("formes", true)]
    [InlineData("formes de base", true)]
    [InlineData("base", false)]
    [InlineData("de base", false)]
    public void Matches_BibliothequeParLeDebutDeSonNom(string search, bool expected) =>
        Assert.Equal(expected, new IconTemplate("t.x", "Serveur", ShapeIcons.Server, ColorEnum.Blue400).Matches(search, "Formes de base"));
}
