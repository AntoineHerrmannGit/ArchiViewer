using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Editing.Text;
using ArchiViewer.ShapeLibrary;
using ArchiViewer.ShapeLibrary.Icons;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.ShapeLibrary;

public sealed class NoteTemplateTests
{
    private static readonly NoteTemplate Class =
        new("code.classe", "Classe", ShapeIcons.Class, ColorEnum.Orange400, "+ Nom : string\n+ Executer() : void");

    [Fact]
    public void CreateNode_NoteAvecLogoMembresEtCouleur()
    {
        var node = Class.CreateNode();

        Assert.Equal((DiagramShapeKind.Note, "Classe"), (node.Shape, node.Title));
        Assert.Equal("+ Nom : string\n+ Executer() : void", node.Body);
        Assert.Equal(ShapeIcons.Class, node.Icon);
        Assert.Equal(ColorEnum.Orange400, node.BorderColor);
        Assert.Equal(DiagramNodeFactory.NoteWidth, node.Width);
        Assert.NotEqual(Class.CreateNode().Id, node.Id);
    }

    [Fact]
    public void Hauteur_LeTitreSeMesureSansLaPlaceDuLogo()
    {
        var measurer = new FakeTextMeasurer();
        var node = Class.CreateNode();

        TextNodeSizing.GetNoteBodyTop(node, measurer);
        node.Icon = null;
        TextNodeSizing.GetNoteBodyTop(node, measurer);

        Assert.Equal(220 - 2 * 10 - (16 + 6), measurer.Calls[0].Width);
        Assert.Equal(220 - 2 * 10, measurer.Calls[1].Width);
    }
}
