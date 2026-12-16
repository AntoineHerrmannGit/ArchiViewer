using ArchiViewer.Domain.Diagrams;
using ArchiViewer.ShapeLibrary;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.ShapeLibrary;

public sealed class ShapeLibraryCatalogTests
{
    private static IShapeLibraryCatalog BuiltIn()
    {
        var services = new ServiceCollection();
        services.AddArchiViewerShapeLibrary();
        return services.BuildServiceProvider().GetRequiredService<IShapeLibraryCatalog>();
    }

    [Fact]
    public void BibliothequesFournies_DansLOrdre()
    {
        var catalog = BuiltIn();
        Assert.Equal(["Formes de base", "Infrastructure", "Clients", "Sécurité et suivi", "Structure de code", "Décisions et pipelines"], catalog.Libraries.Select(library => library.Name));
        Assert.Equal(12 + 21 + 15 + 19, catalog.Libraries.Sum(library => library.Templates.Count));
    }

    [Fact]
    public void BibliothequesFournies_ModelesComplets()
    {
        foreach (var template in BuiltIn().Libraries.SelectMany(library => library.Templates))
        {
            Assert.False(string.IsNullOrWhiteSpace(template.Name));
            Assert.True(IconPath.IsValid(template.IconData), template.Id);
            var expected = template switch
            {
                BasicShapeTemplate basic => basic.Shape,
                NoteTemplate => DiagramShapeKind.Note,
                _ => DiagramShapeKind.Icon
            };
            Assert.Equal(expected, template.CreateNode().Shape);
        }
    }

    [Fact]
    public void BibliothequesFournies_NomsDeTuilesUniques()
    {
        var names = BuiltIn().Libraries.SelectMany(library => library.Templates).Select(template => template.Name).ToArray();
        Assert.Equal(names.Length, names.Distinct(StringComparer.CurrentCultureIgnoreCase).Count());
    }

    [Fact]
    public void Find_ParIdentifiant()
    {
        var catalog = BuiltIn();
        Assert.Equal("Base de données", catalog.Find("infrastructure.base-de-donnees")?.Name);
        Assert.Null(catalog.Find("inconnu"));
    }

    [Fact]
    public void Ordre_SuitOrderPuisNom()
    {
        var catalog = new ShapeLibraryCatalog([
            new TestShapeLibrary("b", 1, TestShapeLibrary.Template("b.1")),
            new TestShapeLibrary("a", 0, TestShapeLibrary.Template("a.1"))
        ]);
        Assert.Equal(["a", "b"], catalog.Libraries.Select(library => library.Id));
    }

    [Fact]
    public void IdentifiantDeBibliothequeEnDouble_Refuse()
    {
        var error = Assert.Throws<ArgumentException>(() => new ShapeLibraryCatalog([
            new TestShapeLibrary("a", 0), new TestShapeLibrary("A", 1)
        ]));
        Assert.StartsWith("Plusieurs bibliothèques de formes portent l’identifiant « a ».", error.Message);
    }

    [Fact]
    public void IdentifiantDeModeleEnDouble_Refuse()
    {
        var error = Assert.Throws<ArgumentException>(() => new ShapeLibraryCatalog([
            new TestShapeLibrary("a", 0, TestShapeLibrary.Template("x")),
            new TestShapeLibrary("b", 1, TestShapeLibrary.Template("x"))
        ]));
        Assert.StartsWith("Plusieurs modèles de forme portent l’identifiant « x ».", error.Message);
    }
}
