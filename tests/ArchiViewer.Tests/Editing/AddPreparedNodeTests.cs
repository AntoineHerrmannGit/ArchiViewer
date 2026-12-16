using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Editing;

public sealed class AddPreparedNodeTests
{
    private readonly EditorFixture _fixture = new();

    private ArchiViewer.Editing.DiagramEditor Editor => _fixture.Editor;

    private static DiagramNode Prepared() => new()
    {
        Title = "Base de données",
        Width = 180,
        Height = 130,
        FillColor = ColorEnum.Teal100,
        ImageData = [1, 2],
        GroupId = Guid.NewGuid(),
        LayerOrder = -5
    };

    [Fact]
    public void SansCascade_CentreExactementSurLePoint()
    {
        Editor.AddShape(DiagramShapeKind.Rectangle, new Point2D(500, 500), new Size2D(1800, 1100));
        var node = Editor.AddNode(Prepared(), new Point2D(400, 300), new Size2D(1800, 1100), cascade: false);

        Assert.Equal((400 - 90d, 300 - 65d), (node.X, node.Y));
        Assert.Equal(130, node.Height);
        Assert.Equal(ColorEnum.Teal100, node.FillColor);
        Assert.Equal([1, 2], node.ImageData);
        Assert.Null(node.GroupId);
        Assert.True(node.LayerOrder > Editor.Document.Nodes[0].LayerOrder);
    }

    [Fact]
    public void AvecCascade_DecaleCommeLaBoiteAOutils()
    {
        Editor.AddShape(DiagramShapeKind.Rectangle, new Point2D(500, 500), new Size2D(1800, 1100));
        var node = Editor.AddNode(Prepared(), new Point2D(400, 300), new Size2D(1800, 1100), cascade: true);
        Assert.Equal((400 - 90d + 35, 300 - 65d + 35), (node.X, node.Y));
    }

    [Fact]
    public void MaintenueDansLeCanevas()
    {
        var node = Editor.AddNode(Prepared(), new Point2D(-50, 2000), new Size2D(1800, 1100), cascade: false);
        Assert.Equal((0d, 1100 - 130d), (node.X, node.Y));
    }

    [Fact]
    public void UneSeuleEntreeDHistorique()
    {
        Editor.AddNode(Prepared(), new Point2D(400, 300), new Size2D(1800, 1100), cascade: false);
        Assert.True(Editor.CanUndo);
        Editor.Undo();
        Assert.Empty(Editor.Document.Nodes);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void FormeDejaPresente_Refusee()
    {
        var node = Editor.AddNode(Prepared(), new Point2D(400, 300), new Size2D(1800, 1100), cascade: false);
        Assert.Throws<ArgumentException>(() => Editor.AddNode(node, new Point2D(400, 300), new Size2D(1800, 1100), cascade: false));
    }
}
