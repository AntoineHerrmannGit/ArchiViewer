using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Tests.Domain;

public sealed class DiagramModelTests
{
    [Fact]
    public void Clone_CopieProfondeAvecImagePartagee()
    {
        var image = new byte[] { 1, 2, 3 };
        var node = new DiagramNode { Title = "A", ImageData = image };
        var edge = new DiagramEdge { SourceId = node.Id, TargetId = Guid.NewGuid(), Label = "x" };
        var document = new DiagramDocument { Title = "Doc", Nodes = [node], Edges = [edge] };

        var clone = document.Clone();
        clone.Nodes[0].Title = "B";
        clone.Edges[0].Label = "y";

        Assert.Equal("A", node.Title);
        Assert.Equal("x", edge.Label);
        Assert.Same(image, clone.Nodes[0].ImageData);
        Assert.NotSame(document.Nodes, clone.Nodes);
    }

    [Fact]
    public void ResetRoute_RevientAuTraceAutomatique()
    {
        var edge = new DiagramEdge { Routing = EdgeRouting.Spline, Waypoints = [new DiagramPoint(1, 2)] };
        Assert.True(edge.HasWaypoints);

        edge.ResetRoute();

        Assert.Empty(edge.Waypoints);
        Assert.False(edge.HasWaypoints);
    }

    [Fact]
    public void LienDroit_IgnoreSesPointsDePassage()
    {
        var edge = new DiagramEdge { Routing = EdgeRouting.Straight, Waypoints = [new DiagramPoint(1, 2)] };
        Assert.False(edge.HasWaypoints);
    }
}
