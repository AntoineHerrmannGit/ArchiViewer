using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Tests.Domain;

public sealed class DiagramModelTests
{
    [Fact]
    public void GetTargetIds_RenvoieLaCiblePrincipalePuisLesAutres()
    {
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var edge = new DiagramEdge { TargetId = a, AdditionalTargetIds = [b, c] };
        Assert.Equal([a, b, c], edge.GetTargetIds());
        Assert.True(edge.HasMultipleTargets);
    }

    [Fact]
    public void SetTargetIds_UneSeuleCibleEffaceLesCiblesSupplementaires()
    {
        var target = Guid.NewGuid();
        var edge = new DiagramEdge { AdditionalTargetIds = [Guid.NewGuid()] };
        edge.SetTargetIds([target]);
        Assert.Equal(target, edge.TargetId);
        Assert.Null(edge.AdditionalTargetIds);
        Assert.False(edge.HasMultipleTargets);
    }

    [Fact]
    public void SetTargetIds_RefuseUneListeVide() =>
        Assert.Throws<ArgumentException>(() => new DiagramEdge().SetTargetIds([]));

    [Fact]
    public void Clone_CopieProfondeAvecImagePartagee()
    {
        var image = new byte[] { 1, 2, 3 };
        var node = new DiagramNode { Title = "A", ImageData = image };
        var edge = new DiagramEdge { SourceId = node.Id, TargetId = Guid.NewGuid(), AdditionalTargetIds = [Guid.NewGuid()] };
        var document = new DiagramDocument { Title = "Doc", Nodes = [node], Edges = [edge] };

        var clone = document.Clone();
        clone.Nodes[0].Title = "B";
        clone.Edges[0].AdditionalTargetIds!.Add(Guid.NewGuid());

        Assert.Equal("A", node.Title);
        Assert.Single(edge.AdditionalTargetIds!);
        Assert.Same(image, clone.Nodes[0].ImageData);
        Assert.NotSame(document.Nodes, clone.Nodes);
    }

    [Fact]
    public void ClearRouteOffsets_EffaceTousLesDecalages()
    {
        var edge = new DiagramEdge
        {
            Control1OffsetX = 1, Control1OffsetY = 1, Control2OffsetX = 2, Control2OffsetY = 2,
            SplinePointOffsetX = 3, SplinePointOffsetY = 3, ManhattanPointOffsetX = 4, ManhattanPointOffsetY = 4
        };
        edge.ClearRouteOffsets();
        Assert.All(
            new[] { edge.Control1OffsetX, edge.Control1OffsetY, edge.Control2OffsetX, edge.Control2OffsetY,
                    edge.SplinePointOffsetX, edge.SplinePointOffsetY, edge.ManhattanPointOffsetX, edge.ManhattanPointOffsetY },
            Assert.Null);
    }
}
