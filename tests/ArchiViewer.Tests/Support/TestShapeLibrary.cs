using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary;

namespace ArchiViewer.Tests.Support;

/// <summary>Bibliothèque de formes de test, d’identifiant et de contenu réglables.</summary>
public sealed class TestShapeLibrary(string id, int order, params ShapeTemplate[] templates) : IShapeLibrary
{
    public string Id => id;

    public string Name => $"Bibliothèque {id}";

    public int Order => order;

    public IReadOnlyList<ShapeTemplate> Templates => templates;

    public static ShapeTemplate Template(string id, string name = "Modèle") =>
        new(id, name, "M0 0L24 24", ColorEnum.Blue100, ColorEnum.Blue500);
}
