using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Tests.Geometry;

/// <summary>Points d’attache fixés : position sur le contour, rangs, et tracé des liens qui en partent.</summary>
public sealed class EdgeAnchorTests
{
    private static readonly EdgeShapeBuilder Builder = new(EdgeRouterCatalog.CreateDefault());

    // Rectangle de 200 × 100 en (100, 100) : centre (200, 150).
    private static DiagramNode Box(double x = 100, double y = 100, double width = 200, double height = 100) =>
        new() { X = x, Y = y, Width = width, Height = height };

    private static EdgeLink Link(DiagramEdge edge, DiagramNode source, DiagramNode target) => new(edge, source, target);

    private static List<Point2D> Points(EdgeShape shape) => PathFlattening.Flatten(shape.Figure);

    [Fact]
    public void Rangs_MilieuPuisTousLes32Px_ALEcartDesCoins()
    {
        var box = Box();
        // Demi-largeur 100 − 16 de marge : 2 rangs ; demi-hauteur 50 − 16 : 1 rang.
        Assert.Equal(2, EdgeAnchorGeometry.MaximumSlot(box, NodeSide.Top));
        Assert.Equal(1, EdgeAnchorGeometry.MaximumSlot(box, NodeSide.Left));
        Assert.Equal(2 * (1 + 2 * 2) + 2 * (1 + 2 * 1), EdgeAnchorGeometry.All(box).Count);
    }

    [Fact]
    public void Position_SurLeContourAvecLEcartDesFleches()
    {
        var box = Box();
        AssertNear(new Point2D(232, 97), EdgeAnchorGeometry.Point(box, new EdgeAnchor(NodeSide.Top, 1)));
        AssertNear(new Point2D(303, 150), EdgeAnchorGeometry.Point(box, new EdgeAnchor(NodeSide.Right, 0)));
        AssertNear(new Point2D(97, 118), EdgeAnchorGeometry.Point(box, new EdgeAnchor(NodeSide.Left, -1)));
    }

    [Fact]
    public void RangQuiNeTientPlus_RameneAuDernier()
    {
        Assert.Equal(new EdgeAnchor(NodeSide.Bottom, -2), EdgeAnchorGeometry.Clamp(Box(), new EdgeAnchor(NodeSide.Bottom, -9)));
        AssertNear(new Point2D(136, 203), EdgeAnchorGeometry.Point(Box(), new EdgeAnchor(NodeSide.Bottom, -9)));
    }

    [Fact]
    public void PlusProche_AimanteDansLeRayon()
    {
        var box = Box();
        Assert.Equal(new EdgeAnchor(NodeSide.Top, 1), EdgeAnchorGeometry.Nearest(box, new Point2D(236, 92), 12));
        Assert.Null(EdgeAnchorGeometry.Nearest(box, new Point2D(200, 150), 12));
    }

    [Theory]
    [InlineData(EdgeRouting.Straight)]
    [InlineData(EdgeRouting.Spline)]
    [InlineData(EdgeRouting.Manhattan)]
    public void LienFixe_PartEtArriveExactementAuxPointsDAttache(EdgeRouting routing)
    {
        var (source, target) = (Box(), Box(500, 400));
        var edge = new DiagramEdge
        {
            SourceId = source.Id, TargetId = target.Id, Routing = routing,
            SourceAnchor = new EdgeAnchor(NodeSide.Right, 1), TargetAnchor = new EdgeAnchor(NodeSide.Top, -1)
        };
        var shape = Builder.Build(edge, source, target);
        var points = Points(shape);

        AssertNear(new Point2D(303, 182), points[0]);
        AssertNear(new Point2D(568, 397), points[^1]);
    }

    [Fact]
    public void ManhattanFixe_SortParLeCoteDuPoint_LeMoinsDeCoins()
    {
        // Départ à droite, arrivée en haut d’une forme en bas à droite : un L, un seul coin.
        var (source, target) = (Box(), Box(500, 400));
        var edge = new DiagramEdge
        {
            SourceId = source.Id, TargetId = target.Id, Routing = EdgeRouting.Manhattan,
            SourceAnchor = new EdgeAnchor(NodeSide.Right, 0), TargetAnchor = new EdgeAnchor(NodeSide.Top, 0)
        };
        var points = Points(Builder.Build(edge, source, target));
        Assert.Equal([new Point2D(303, 150), new Point2D(600, 150), new Point2D(600, 397)], points.Select(Round).ToList());
    }

    [Fact]
    public void SegmentRelieAUnPointFixe_SansPoignee()
    {
        var (source, target) = (Box(), Box(500, 400));
        var edge = new DiagramEdge
        {
            SourceId = source.Id, TargetId = target.Id, Routing = EdgeRouting.Manhattan,
            SourceAnchor = new EdgeAnchor(NodeSide.Bottom, 2)
        };
        var free = new DiagramEdge { SourceId = source.Id, TargetId = target.Id, Routing = EdgeRouting.Manhattan };
        Assert.Equal(3, Builder.Build(free, source, target).EditHandles.Count);
        Assert.DoesNotContain(Builder.Build(edge, source, target).EditHandles, handle => handle.Index == 0);
    }

    [Fact]
    public void ExtremiteFixe_LesAutresLiensSEnEcartent()
    {
        // Deux liens Manhattan arrivent en haut de B ; l’un est fixé au milieu, l’autre s’écarte de 32 px.
        var b = Box(300, 400);
        var (a, c) = (Box(150, 0, 100, 60), Box(550, 0, 100, 60));
        var fixedEdge = new DiagramEdge
        {
            SourceId = a.Id, TargetId = b.Id, Routing = EdgeRouting.Manhattan, TargetAnchor = new EdgeAnchor(NodeSide.Top, 0)
        };
        var freeEdge = new DiagramEdge { SourceId = c.Id, TargetId = b.Id, Routing = EdgeRouting.Manhattan };
        var shapes = Builder.Arrange([Link(fixedEdge, a, b), Link(freeEdge, c, b)]).Shapes;

        var (fixedEnd, freeEnd) = (Points(shapes[0]!)[^1], Points(shapes[1]!)[^1]);
        AssertNear(new Point2D(400, 397), fixedEnd);
        Assert.True((freeEnd - fixedEnd).Length >= EdgeAnchor.Spacing - 0.5, $"écart {(freeEnd - fixedEnd).Length}");
    }

    private static Point2D Round(Point2D point) => new(Math.Round(point.X, 2), Math.Round(point.Y, 2));

    private static void AssertNear(Point2D expected, Point2D actual)
    {
        Assert.Equal(expected.X, actual.X, 1);
        Assert.Equal(expected.Y, actual.Y, 1);
    }
}
