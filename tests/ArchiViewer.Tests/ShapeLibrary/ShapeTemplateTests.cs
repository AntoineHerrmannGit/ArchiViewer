using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.Tests.ShapeLibrary;

public sealed class ShapeTemplateTests
{
    private static readonly ShapeTemplate Database =
        new("infrastructure.base-de-donnees", "Base de données", ShapeIcons.Database, ColorEnum.Teal100, ColorEnum.Teal500, "bdd sql");

    [Fact]
    public void CreateNode_FormePrereglee()
    {
        var node = Database.CreateNode();
        Assert.Equal("Base de données", node.Title);
        Assert.Equal(DiagramShapeKind.Rectangle, node.Shape);
        Assert.Equal((180d, 130d), (node.Width, node.Height));
        Assert.Equal((ColorEnum.Teal100, ColorEnum.Teal500), (node.FillColor, node.BorderColor));
        Assert.Equal(DiagramTextAlignment.Center, node.TextAlignment);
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
    public void Matches_NomMotsClesEtBibliotheque(string search) =>
        Assert.True(Database.Matches(search, "Infrastructure"));

    [Theory]
    [InlineData("cache")]
    [InlineData("base cache")]
    public void Matches_ChaqueMotDoitFigurer(string search) =>
        Assert.False(Database.Matches(search, "Infrastructure"));
}
