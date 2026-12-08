using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.History;

namespace ArchiViewer.Tests.Editing;

public sealed class DiagramHistoryTests
{
    private static DiagramDocument Doc(string title, byte[]? image = null) =>
        new() { Title = title, Nodes = [new DiagramNode { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), ImageData = image }] };

    [Fact]
    public void Record_PuisUndoRedo()
    {
        var history = new DiagramHistory();
        history.Reset(Doc("A"));
        Assert.False(history.IsDirty);

        Assert.True(history.Record(Doc("B"), coalesceTextInput: false));
        Assert.True(history.IsDirty);
        Assert.True(history.CanUndo);

        Assert.Equal("A", history.Undo()!.Title);
        Assert.False(history.IsDirty);
        Assert.Equal("B", history.Redo()!.Title);
        Assert.Null(history.Redo());
    }

    [Fact]
    public void Record_SansChangement_NeCreeRien()
    {
        var history = new DiagramHistory();
        history.Reset(Doc("A"));
        Assert.False(history.Record(Doc("A"), coalesceTextInput: false));
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void Record_ImagesComparéesParContenu()
    {
        var history = new DiagramHistory();
        history.Reset(Doc("A", [1, 2]));
        Assert.False(history.Record(Doc("A", [1, 2]), coalesceTextInput: false));
        Assert.True(history.Record(Doc("A", [1, 3]), coalesceTextInput: false));
    }

    [Fact]
    public void SaisieDeTexte_FusionneeJusquALaFinDeLaSaisie()
    {
        var history = new DiagramHistory();
        history.Reset(Doc(""));
        history.Record(Doc("a"), coalesceTextInput: true);
        history.Record(Doc("ab"), coalesceTextInput: true);
        history.Record(Doc("abc"), coalesceTextInput: true);
        Assert.Equal(1, history.UndoCount);

        history.EndTextInputCoalescing();
        history.Record(Doc("abcd"), coalesceTextInput: true);
        Assert.Equal(2, history.UndoCount);
        Assert.Equal("abc", history.Undo()!.Title);
    }

    [Fact]
    public void NouvelleModification_VideRetablir()
    {
        var history = new DiagramHistory();
        history.Reset(Doc("A"));
        history.Record(Doc("B"), false);
        history.Undo();
        history.Record(Doc("C"), false);
        Assert.False(history.CanRedo);
    }

    [Fact]
    public void AuPlusCentEntrees()
    {
        var history = new DiagramHistory();
        history.Reset(Doc("0"));
        for (var index = 1; index <= 150; index++)
            history.Record(Doc(index.ToString()), false);

        Assert.Equal(DiagramHistory.MaximumEntries, history.UndoCount);
        string? last = null;
        while (history.Undo() is { } document)
            last = document.Title;
        Assert.Equal("50", last);
    }

    [Fact]
    public void MarkSaved_RendLeDocumentPropre()
    {
        var history = new DiagramHistory();
        history.Reset(Doc("A"));
        history.Record(Doc("B"), false);
        history.MarkSaved(Doc("B"));
        Assert.False(history.IsDirty);
        Assert.True(history.CanUndo);
        history.Undo();
        Assert.True(history.IsDirty);
    }

    [Fact]
    public void LesCopiesRenduesNeModifientPasLHistorique()
    {
        var history = new DiagramHistory();
        history.Reset(Doc("A"));
        history.Record(Doc("B"), false);
        history.Undo()!.Nodes[0].X = 999;
        history.Redo();
        Assert.Equal(120, history.Undo()!.Nodes[0].X);
    }

    [Fact]
    public void Translate_DecaleTousLesInstantanesUneSeuleFois()
    {
        var history = new DiagramHistory();
        var start = Doc("A");
        history.Reset(start);
        var moved = Doc("B");
        history.Record(moved, false);

        history.Translate(1800, 0);

        Assert.Equal(120 + 1800, history.Undo()!.Nodes[0].X);
        Assert.Equal(120 + 1800, history.Redo()!.Nodes[0].X);
    }
}
