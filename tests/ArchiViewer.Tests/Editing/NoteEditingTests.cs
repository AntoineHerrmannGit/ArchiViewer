using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.History;
using ArchiViewer.Editing.Text;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Editing;

/// <summary>
/// Note : titre et zone de texte. Hauteurs calculées avec la mesure simulée (titre : lignes de 19 px ;
/// texte : lignes de 16 px) : marge 10 + titre + séparation 13 + texte + marge 10.
/// </summary>
public sealed class NoteEditingTests
{
    private readonly EditorFixture _fixture = new();

    private ArchiViewer.Editing.DiagramEditor Editor => _fixture.Editor;

    private DiagramNode Note(string title = "Note", string body = "Texte") =>
        new() { Shape = DiagramShapeKind.Note, Title = title, Body = body, Width = 220, Height = 100 };

    [Fact]
    public void Modele_ValeursParDefaut()
    {
        var node = new DiagramNode();
        Assert.Equal(string.Empty, node.Body);
        Assert.True(node.ShowBodySeparator);
        Assert.False(node.IsNote);
        Assert.True(new DiagramNode { Shape = DiagramShapeKind.Note }.IsNote);
    }

    [Fact]
    public void AddNode_NoteAvecTitreTexteEtHauteurAjustee()
    {
        var node = Editor.AddShape(DiagramShapeKind.Note, new Point2D(1000, 500), new Size2D(1800, 1100), "Note");

        Assert.Equal(("Note", "Texte de la note"), (node.Title, node.Body));
        Assert.Equal(NoteLayout.DefaultWidth, node.Width);
        Assert.Equal(10 + 19 + 13 + 16 + 10, node.Height);
        Assert.True(node.ShowBodySeparator);
        Assert.Equal(DiagramShapeKind.Note, node.Shape);
        Assert.True(Editor.CanUndo);
    }

    [Fact]
    public void Texte_LaHauteurSuitLeContenu_UneEntreeDHistorique()
    {
        var note = Note();
        _fixture.Load([note]);
        Assert.Equal(68, note.Height); // hauteur recalculée au chargement

        Editor.SetNodeBody(note.Id, "ligne 1\nligne 2\nligne 3");

        Assert.Equal(10 + 19 + 13 + 3 * 16 + 10, note.Height);
        Assert.Equal(1, _fixture.HistoryChanges);
        Assert.True(Editor.Undo());
        var restored = Editor.Document.Nodes[0]; // l’annulation remplace le document par un instantané
        Assert.Equal(("Texte", 68.0), (restored.Body, restored.Height));
    }

    [Fact]
    public void TitreSurPlusieursLignes_DecaleLaZoneDeTexte()
    {
        var note = Note(title: "a\nb");
        _fixture.Load([note]);
        Assert.Equal(10 + 2 * 19 + 13, Editor.GetNoteBodyTop(note.Id));
        Assert.Equal(10 + 2 * 19 + 13 + 16 + 10, note.Height);
    }

    [Fact]
    public void DebutDeLaZoneDeTexte_NullPourUneAutreForme()
    {
        var note = Note();
        var rectangle = _fixture.Node();
        _fixture.Load([note, rectangle]);
        Assert.Equal(42, Editor.GetNoteBodyTop(note.Id));
        Assert.Null(Editor.GetNoteBodyTop(rectangle.Id));
    }

    [Fact]
    public void Separation_ModifiableEtAnnulable()
    {
        var note = Note();
        _fixture.Load([note]);

        Editor.SetBodySeparator([note.Id], false);
        Assert.False(note.ShowBodySeparator);
        Assert.Equal(68, note.Height); // l’espace de séparation reste : la hauteur ne change pas
        Assert.True(Editor.Undo());
        Assert.True(Editor.Document.Nodes[0].ShowBodySeparator);
    }

    [Fact]
    public void ChangerDeForme_HauteurEtTexteConserve()
    {
        var note = Note(body: "à garder");
        _fixture.Load([note]);

        Editor.SetShape([note.Id], DiagramShapeKind.Rectangle);
        Assert.Equal((100.0, "à garder"), (note.Height, note.Body));

        Editor.SetShape([note.Id], DiagramShapeKind.Note);
        Assert.Equal(68, note.Height);

        Editor.SetShape([note.Id], DiagramShapeKind.Text);
        Editor.SetShape([note.Id], DiagramShapeKind.Note);
        Assert.Equal(68, note.Height);
    }

    [Fact]
    public void Comparaison_TexteEtSeparationComptent()
    {
        var first = new DiagramDocument { Nodes = [Note()] };
        var second = first.Clone();
        Assert.True(DiagramDocumentComparer.AreEqual(first, second));
        second.Nodes[0].Body = "autre";
        Assert.False(DiagramDocumentComparer.AreEqual(first, second));
        second = first.Clone();
        second.Nodes[0].ShowBodySeparator = false;
        Assert.False(DiagramDocumentComparer.AreEqual(first, second));
    }
}
