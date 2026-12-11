using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Editing;

/// <summary>L’éditeur dessine les liens écartés, et redessine les liens dont l’écartement peut changer.</summary>
public sealed class EdgeSpreadingEditorTests
{
    private readonly EditorFixture _fixture = new();

    [Fact]
    public void DeuxLiensEntreLesMemesFormes_FormesEcartees()
    {
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(400, 0));
        var (first, second) = (_fixture.Edge(a, b), _fixture.Edge(a, b));
        _fixture.Load([a, b], [first, second]);

        var shapes = new[] { first, second }.Select(edge => _fixture.Editor.GetEdgeShape(edge.Id)!).ToList();
        Assert.All(shapes, shape => Assert.False(shape.EndOffsets.IsNone));
        Assert.Equal(EdgeEndSpreading.Spacing, Math.Abs(shapes[0].Figure.Start.Y - shapes[1].Figure.Start.Y), 6);
    }

    [Fact]
    public void DeplacerUneForme_SignaleAussiLesLiensDeSesVoisines()
    {
        var (a, b, c) = (_fixture.Node(0, 0), _fixture.Node(400, 0), _fixture.Node(800, 0));
        var (moved, neighbor) = (_fixture.Edge(a, b), _fixture.Edge(b, c));
        _fixture.Load([a, b, c], [moved, neighbor]);

        _fixture.Editor.PreviewMoveNodes(new Dictionary<Guid, Point2D> { [a.Id] = new(0, 0) }, new Vector2D(0, 30));

        Assert.Contains(neighbor.Id, _fixture.Changes[^1].EdgeIds);
    }

    [Fact]
    public void SupprimerUnLien_SignaleLesAutresLiensDeSesFormes()
    {
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(400, 0));
        var (removed, kept) = (_fixture.Edge(a, b), _fixture.Edge(a, b));
        _fixture.Load([a, b], [removed, kept]);

        Assert.True(_fixture.Editor.DeleteEdge(removed.Id));

        Assert.Contains(kept.Id, _fixture.Changes[^1].EdgeIds);
        Assert.True(_fixture.Editor.GetEdgeShape(kept.Id)!.EndOffsets.IsNone);
    }
}
