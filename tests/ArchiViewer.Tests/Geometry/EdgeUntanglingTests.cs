using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Geometry;

/// <summary>Dénouage : des liens écartés sur une même forme qui se croisent échangent leurs places.</summary>
public sealed class EdgeUntanglingTests
{
    private static readonly EdgeShapeBuilder Builder = new(EdgeRouterCatalog.CreateDefault());

    private static DiagramNode Node(double x, double y, double width, double height) =>
        new() { X = x, Y = y, Width = width, Height = height };

    private static EdgeLink Link(DiagramNode source, DiagramNode target, EdgeRouting routing) =>
        new(new DiagramEdge { SourceId = source.Id, TargetId = target.Id, Routing = routing }, source, target);

    private static Point2D End(EdgeShape shape) => shape.Figure.Segments[^1].End;

    /// <summary>Trois formes : A → B et C → B arrivent côte à côte en bas de B, mais dans l’ordre qui les croise.</summary>
    private static List<EdgeLink> TroisFormesEnV()
    {
        var (a, b, c) = (Node(351, 197, 100, 50), Node(499, 34, 100, 50), Node(36, 470, 140, 80));
        return [Link(a, b, EdgeRouting.Manhattan), Link(c, b, EdgeRouting.Manhattan)];
    }

    [Fact]
    public void TroisFormesEnV_ArriveesEchangees_PlusDeCroisement()
    {
        var links = TroisFormesEnV();
        var tangled = Builder.Arrange(links, EdgeLayoutMemory.Empty).Shapes;
        var untangled = Builder.Arrange(links);

        Assert.Equal(1, LinkCrossings.Count(links, tangled));
        Assert.Equal(0, LinkCrossings.Count(links, untangled.Shapes));
        // Les deux arrivées ont échangé leurs places sur B ; les liens gardent leur tracé par défaut.
        Assert.Empty(untangled.Memory.Paths);
        Assert.Equal(End(tangled[0]!).X, End(untangled.Shapes[1]!).X, 6);
        Assert.Equal(End(tangled[1]!).X, End(untangled.Shapes[0]!).X, 6);
    }

    [Fact]
    public void DeuxFormes_LiensCroisesEnX_Denoues()
    {
        var (a, b) = (Node(266, 154, 100, 50), Node(344, 279, 140, 80));
        List<EdgeLink> links = [Link(a, b, EdgeRouting.Manhattan), Link(b, a, EdgeRouting.Spline)];

        Assert.Equal(1, LinkCrossings.Count(links, Builder.Arrange(links, EdgeLayoutMemory.Empty).Shapes));
        Assert.Equal(0, LinkCrossings.Count(links, Builder.Arrange(links).Shapes));
    }

    [Fact]
    public void SansCroisement_OrdreOrdinaire()
    {
        // Deux sources de part et d’autre, au-dessus de la cible : l’ordre ordinaire ne croise rien, il reste.
        var target = Node(200, 300, 200, 100);
        var (left, right) = (Node(0, 0, 100, 50), Node(500, 0, 100, 50));
        List<EdgeLink> links = [Link(right, target, EdgeRouting.Manhattan), Link(left, target, EdgeRouting.Manhattan)];

        var ordinary = Builder.Arrange(links, EdgeLayoutMemory.Empty).Shapes;
        var shapes = Builder.Arrange(links).Shapes;
        Assert.Equal(0, LinkCrossings.Count(links, ordinary));
        for (var index = 0; index < links.Count; index++)
            Assert.Equal(End(ordinary[index]!), End(shapes[index]!));
    }

    [Fact]
    public void OrdreFige_GardeLOrdreMemorise_SansDenouer()
    {
        var links = TroisFormesEnV();
        var arrangement = Builder.Arrange(links);
        Assert.Equal(1, arrangement.Memory.OrderCount);

        // Le même ordre, figé, redonne le dessin dénoué.
        var frozen = Builder.Arrange(links, arrangement.Memory).Shapes;
        for (var index = 0; index < links.Count; index++)
            Assert.Equal(End(arrangement.Shapes[index]!), End(frozen[index]!));

        // Figé dans l’ordre ordinaire (mémorisé avant le dénouage), le croisement reste pendant le geste.
        var ordinary = Builder.Arrange(links, EdgeLayoutMemory.Empty);
        Assert.Equal(1, LinkCrossings.Count(links, Builder.Arrange(links, ordinary.Memory).Shapes));
    }
}
