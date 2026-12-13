using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary;
using ArchiViewer.ShapeLibrary.Libraries;

namespace ArchiViewer.Tests.ShapeLibrary;

/// <summary>Bibliothèque « Formes de base » : un modèle par type de forme, créé avec les valeurs par défaut du type.</summary>
public sealed class BasicShapesLibraryTests
{
    private static readonly BasicShapesLibrary Library = new();

    [Fact]
    public void Premiere_bibliotheque()
    {
        Assert.Equal(("formes-de-base", "Formes de base", 0), (Library.Id, Library.Name, Library.Order));
        Assert.Equal(
            ["Rectangle", "Ellipse", "Losange", "Texte", "Note", "Triangle", "Hexagone", "Octogone", "Parallélogramme", "Cylindre", "Document", "Nuage"],
            Library.Templates.Select(template => template.Name));
    }

    [Fact]
    public void Chaque_type_de_forme_autre_que_l_icone_a_son_modele()
    {
        var shapes = Library.Templates.Cast<BasicShapeTemplate>().Select(template => template.Shape).ToHashSet();

        Assert.Equal(Enum.GetValues<DiagramShapeKind>().Where(shape => shape != DiagramShapeKind.Icon).ToHashSet(), shapes);
    }

    [Fact]
    public void Vignettes_valides()
    {
        foreach (var template in Library.Templates)
            Assert.True(IconPath.IsValid(template.IconData), template.Id);
    }

    [Fact]
    public void La_forme_creee_porte_le_nom_du_modele_et_les_valeurs_du_type()
    {
        foreach (var template in Library.Templates.Cast<BasicShapeTemplate>())
        {
            var node = template.CreateNode();
            var expected = DiagramNodeFactory.Create(template.Shape, template.Name);

            Assert.Equal(template.Shape, node.Shape);
            Assert.Equal(template.Name, node.Title);
            Assert.Equal((expected.Width, expected.Height, expected.Body), (node.Width, node.Height, node.Body));
            Assert.Equal((expected.BorderStyle, expected.BorderColor), (node.BorderStyle, node.BorderColor));
            Assert.NotEqual(template.CreateNode().Id, node.Id);
        }
    }

    [Fact]
    public void Note_et_texte_gardent_leurs_reglages()
    {
        var note = DiagramNodeFactory.Create(DiagramShapeKind.Note, "Note");
        var text = DiagramNodeFactory.Create(DiagramShapeKind.Text, "Texte");

        Assert.Equal((220, "Texte de la note"), (note.Width, note.Body));
        Assert.Equal((24, LineStyle.Transparent, ColorEnum.Transparent), (text.Height, text.BorderStyle, text.BorderColor));
    }

    [Fact]
    public void Une_icone_ne_se_cree_pas_sans_son_modele() =>
        Assert.Throws<ArgumentException>(() => DiagramNodeFactory.Create(DiagramShapeKind.Icon, "Icône"));
}
