using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Presentation;

/// <summary>Note dans l’interface : ajout, édition sur place du titre ou du texte, propriétés, menu contextuel.</summary>
public sealed class NotePresentationTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();

    private ArchiViewer.Presentation.Diagram.DiagramViewModel Diagram => _fixture.Diagram;

    private DiagramNode LoadNote()
    {
        var note = new DiagramNode { Shape = DiagramShapeKind.Note, Title = "Titre", Body = "Texte", X = 100, Y = 100, Width = 220 };
        _fixture.Load([note]);
        return note;
    }

    [Fact]
    public void AjouterUneNote_SelectionneeAvecSesProprietes()
    {
        Diagram.AddShape(DiagramShapeKind.Note);

        var node = Assert.Single(Diagram.Nodes).Node;
        Assert.True(node.IsNote);
        Assert.Equal("PROPRIÉTÉS DE LA NOTE", _fixture.Properties.Header);
        Assert.True(_fixture.Properties.Shape.IsNote);
        Assert.True(_fixture.Properties.Shape.ShowsTextAlignment);
        Assert.Equal("Texte de la note", _fixture.Properties.Shape.Body);
    }

    [Fact]
    public void DoubleClicSousLeTitre_EditeLeTexte_ValideEnUneEntree()
    {
        var note = LoadNote();
        var view = Diagram.Nodes.Single();

        Diagram.PointerDownOnNode(note.Id, new Point2D(150, 100 + 50), control: false, clickCount: 2);
        Assert.True(view.IsEditingBody);
        Assert.False(view.IsEditingTitle);

        view.EditingText = "Nouveau\ntexte";
        Assert.Equal("Nouveau\ntexte", note.Body); // aperçu immédiat
        Diagram.FinishTitleEdit(commit: true);

        Assert.False(view.IsEditingBody);
        Assert.Equal(10 + 19 + 13 + 2 * 16 + 10, note.Height);
        Assert.True(Diagram.Editor.Undo());
        Assert.Equal("Texte", Diagram.Editor.Document.Nodes[0].Body); // l’annulation remplace le document
        Assert.False(Diagram.Editor.CanUndo);
    }

    [Fact]
    public void DoubleClicSurLeTitre_EditeLeTitre()
    {
        var note = LoadNote();
        var view = Diagram.Nodes.Single();

        Diagram.PointerDownOnNode(note.Id, new Point2D(150, 100 + 15), control: false, clickCount: 2);

        Assert.True(view.IsEditingTitle);
        Assert.False(view.IsEditingBody);
    }

    [Fact]
    public void EditionDuTexte_EchapAnnule()
    {
        var note = LoadNote();
        var view = Diagram.Nodes.Single();
        Diagram.BeginBodyEdit(note.Id);
        view.EditingText = "brouillon";

        Diagram.FinishTitleEdit(commit: false);

        Assert.Equal("Texte", note.Body);
        Assert.False(Diagram.Editor.CanUndo);
    }

    [Fact]
    public void EditionDuTexte_SansEffetSurUneAutreForme()
    {
        var node = PresentationFixture.Node();
        _fixture.Load([node]);
        Diagram.BeginBodyEdit(node.Id);
        Assert.False(Diagram.Nodes.Single().IsEditingBody);
        Assert.Null(Diagram.EditingNode);
    }

    [Fact]
    public void Proprietes_TexteEtSeparation()
    {
        var note = LoadNote();
        Diagram.SelectNode(note.Id);
        var shape = _fixture.Properties.Shape;

        shape.Body = "T";
        shape.Body = "Te";
        Assert.Equal("Te", note.Body);
        shape.ShowBodySeparator = false;
        Assert.False(note.ShowBodySeparator);

        Assert.True(Diagram.Editor.Undo());
        Assert.True(Diagram.Editor.Document.Nodes[0].ShowBodySeparator);
        Assert.True(Diagram.Editor.Undo());
        Assert.Equal("Texte", Diagram.Editor.Document.Nodes[0].Body); // les frappes sont fusionnées
        Assert.False(Diagram.Editor.CanUndo);
    }

    [Fact]
    public void MenuContextuel_SeparationProposeePourLesNotes()
    {
        var note = LoadNote();
        var menu = Diagram.OpenNodeContextMenu(note.Id);
        var separator = Assert.Single(menu, item => item.Header == "Séparer le titre du texte");
        Assert.Equal(["Oui", "Non"], separator.Children.Select(item => item.Header));
        Assert.True(separator.Children[0].IsChecked);

        separator.Children[1].Command!.Execute(null);
        Assert.False(note.ShowBodySeparator);
        Assert.Contains(menu, item => item.Header == "Forme" && item.Children.Any(child => child.Header == "Note"));
    }

    [Fact]
    public void MenuContextuel_PasDeSeparationPourUnRectangle()
    {
        var node = PresentationFixture.Node();
        _fixture.Load([node]);
        Assert.DoesNotContain(Diagram.OpenNodeContextMenu(node.Id), item => item.Header == "Séparer le titre du texte");
    }

    public void Dispose() => _fixture.Dispose();
}
