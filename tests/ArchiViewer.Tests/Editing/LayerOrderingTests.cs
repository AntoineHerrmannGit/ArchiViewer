using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.Layers;

namespace ArchiViewer.Tests.Editing;

public sealed class LayerOrderingTests
{
    [Fact]
    public void Empilement_PlanPuisLiensAvantFormesPuisOrdreDuDocument()
    {
        var (a, b) = (new DiagramNode { LayerOrder = 5 }, new DiagramNode { LayerOrder = 1 });
        var edge = new DiagramEdge { SourceId = a.Id, TargetId = b.Id, LayerOrder = 5 };
        var document = new DiagramDocument { Nodes = [a, b], Edges = [edge] };

        Assert.Equal([b.Id, edge.Id, a.Id], LayerOrdering.GetEntries(document).Select(entry => entry.Id));
        Assert.True(LayerOrdering.Normalize(document));
        Assert.Equal((0, 1, 2), (b.LayerOrder, edge.LayerOrder, a.LayerOrder));
        Assert.False(LayerOrdering.Normalize(document));
    }

    [Fact]
    public void Move_GardeLOrdreRelatifDesElementsDeplaces()
    {
        var nodes = Enumerable.Range(0, 4).Select(index => new DiagramNode { LayerOrder = index }).ToList();
        var document = new DiagramDocument { Nodes = nodes };

        Assert.True(LayerOrdering.Move(document, [LayerEntry.Node(nodes[2].Id), LayerEntry.Node(nodes[0].Id)], int.MaxValue));
        Assert.Equal([nodes[1].Id, nodes[3].Id, nodes[0].Id, nodes[2].Id], LayerOrdering.GetEntries(document).Select(entry => entry.Id));

        Assert.True(LayerOrdering.Move(document, [LayerEntry.Node(nodes[2].Id)], 0));
        Assert.Equal(nodes[2].Id, LayerOrdering.GetEntries(document)[0].Id);
        Assert.False(LayerOrdering.Move(document, [LayerEntry.Node(nodes[2].Id)], 0));
    }

    [Fact]
    public void FrontLayerOrder_RenumeroteQuandLesPlansSontTropGrands()
    {
        var document = new DiagramDocument { Nodes = [new DiagramNode { LayerOrder = int.MaxValue / 2 }, new DiagramNode { LayerOrder = 3 }] };
        Assert.Equal(2, LayerOrdering.GetFrontLayerOrder(document));
        Assert.Equal(1, document.Nodes[0].LayerOrder);
        Assert.Equal(4, LayerOrdering.GetFrontLayerOrder(new DiagramDocument { Nodes = [new DiagramNode { LayerOrder = 3 }] }));
        Assert.Equal(0, LayerOrdering.GetFrontLayerOrder(new DiagramDocument()));
    }
}
