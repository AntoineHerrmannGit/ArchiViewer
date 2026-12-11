using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Tests.Geometry;

/// <summary>Écartement des liens qui arrivent au même endroit d’une forme, et tracé de recherche de l’optimiseur.</summary>
public sealed class EdgeSpreadingTests
{
    private const double Gap = NodeOutline.ArrowGap;

    private static readonly EdgeShapeBuilder Builder = new(EdgeRouterCatalog.CreateDefault());

    private static DiagramNode Node(double x, double y, double width = 100, double height = 50) =>
        new() { X = x, Y = y, Width = width, Height = height };

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target, EdgeRouting routing = EdgeRouting.Straight) =>
        new() { SourceId = source.Id, TargetId = target.Id, Routing = routing };

    private static IReadOnlyList<EdgeShape> BuildAll(params (DiagramEdge Edge, DiagramNode Source, DiagramNode Target)[] links) =>
        Builder.BuildAll(links.Select(link => new EdgeLink(link.Edge, link.Source, link.Target)).ToList()).Select(shape => shape!).ToList();

    private static Point2D End(EdgeShape shape) => shape.Figure.Segments[^1].End;

    [Fact]
    public void LienSeul_VisLeCentre()
    {
        var (a, b) = (Node(0, 0), Node(300, 0));
        var shape = Assert.Single(BuildAll((Edge(a, b), a, b)));
        Assert.True(shape.EndOffsets.IsNone);
        Assert.Equal(25, shape.Figure.Start.Y, 6);
        Assert.Equal(100 + Gap, shape.Figure.Start.X, 3);
    }

    [Fact]
    public void DeuxLiensEntreLesMemesFormes_ParallelesEtEcartes()
    {
        var (a, b) = (Node(0, 0), Node(300, 0));
        var shapes = BuildAll((Edge(a, b), a, b), (Edge(a, b), a, b));

        // De part et d’autre de l’axe y = 25, à 16 px l’un de l’autre, dans le même ordre aux deux bouts.
        Assert.Equal(25 - EdgeEndSpreading.Spacing / 2, shapes[0].Figure.Start.Y, 6);
        Assert.Equal(25 - EdgeEndSpreading.Spacing / 2, End(shapes[0]).Y, 6);
        Assert.Equal(25 + EdgeEndSpreading.Spacing / 2, shapes[1].Figure.Start.Y, 6);
        Assert.Equal(25 + EdgeEndSpreading.Spacing / 2, End(shapes[1]).Y, 6);
    }

    [Fact]
    public void ManhattanSurLeMemeCote_EcartesDansLOrdreDeLeursSources()
    {
        // Deux sources en bas à gauche et en bas à droite ; les deux liens arriveraient au milieu du bas de la cible.
        var target = Node(0, 0, 200, 100);
        var (left, right) = (Node(-350, 300), Node(400, 300));
        var shapes = BuildAll(
            (Edge(left, target, EdgeRouting.Manhattan), left, target),
            (Edge(right, target, EdgeRouting.Manhattan), right, target));

        Assert.Equal(new Point2D(100 - EdgeEndSpreading.Spacing / 2, 100 + Gap), Round(End(shapes[0])));
        Assert.Equal(new Point2D(100 + EdgeEndSpreading.Spacing / 2, 100 + Gap), Round(End(shapes[1])));
        foreach (var shape in shapes)
        {
            // Dernier segment vertical : toujours perpendiculaire au côté.
            var last = shape.Figure.GetControlPolygon().ToArray()[^2];
            Assert.Equal(End(shape).X, last.X, 6);
        }
        // Les sources, seules sur leur forme, ne sont pas décalées.
        Assert.True(shapes.All(shape => shape.EndOffsets.Source == default));
    }

    [Fact]
    public void CoteTropCourt_EcartResserre()
    {
        // Côté de 40 px : 20 − 16 (coin arrondi) = 4 px de part et d’autre du centre pour trois liens.
        var (a, b) = (Node(0, 0, 100, 40), Node(300, 0, 100, 40));
        var shapes = BuildAll((Edge(a, b), a, b), (Edge(a, b), a, b), (Edge(a, b), a, b));
        Assert.Equal([16d, 20d, 24d], shapes.Select(shape => Math.Round(shape.Figure.Start.Y, 6)));
    }

    [Fact]
    public void PointsDePassage_ExtremitesLaisseesTellesQuelles()
    {
        var (a, b) = (Node(0, 0), Node(0, 300));
        var routed = Edge(a, b, EdgeRouting.Manhattan);
        routed.Waypoints = [new DiagramPoint(50, 200)];
        var shapes = BuildAll((routed, a, b), (Edge(a, b), a, b));
        Assert.All(shapes, shape => Assert.True(shape.EndOffsets.IsNone));
    }

    [Fact]
    public void TraceDeRecherche_ExtremitesSurLeRectangleEnglobant()
    {
        var (a, b) = (Node(0, 0), Node(300, 0));
        var search = Builder.SearchShapes;
        var shapes = search.BuildAll([new EdgeLink(Edge(a, b), a, b), new EdgeLink(Edge(a, b), a, b)]);

        // Sans découpe au contour ni écartement : les deux liens vont de (100, 25) à (300, 25).
        Assert.All(shapes, shape =>
        {
            Assert.Equal(new Point2D(100, 25), shape!.Figure.Start);
            Assert.Equal(new Point2D(300, 25), End(shape));
        });
        Assert.Same(search, search.SearchShapes);
    }

    private static Point2D Round(Point2D point) => new(Math.Round(point.X, 6), Math.Round(point.Y, 6));
}
