using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Tests.Geometry;

public sealed class GeometryTests
{
    private static readonly EdgeShapeBuilder Builder = new(EdgeRouterCatalog.CreateDefault());

    private static DiagramNode Node(double x, double y, double width = 100, double height = 50) =>
        new() { X = x, Y = y, Width = width, Height = height };

    private static DiagramEdge Edge(DiagramNode source, params DiagramNode[] targets)
    {
        var edge = new DiagramEdge { SourceId = source.Id };
        edge.SetTargetIds(targets.Select(target => target.Id).ToList());
        return edge;
    }

    [Fact]
    public void PointDeConnexion_SurLeBordDuRectangleEnglobant()
    {
        var node = Node(0, 0);
        Assert.Equal(new Point2D(100, 25), NodeGeometry.GetConnectionPoint(node, new Point2D(500, 25)));
        Assert.Equal(new Point2D(50, 0), NodeGeometry.GetConnectionPoint(node, new Point2D(50, -300)));
        Assert.Equal(new Point2D(50, 25), NodeGeometry.GetConnectionPoint(node, new Point2D(50, 25)));
    }

    [Fact]
    public void LienDroit_RelieLesBordsEtPlaceLeLibelleAuMilieu()
    {
        var (a, b) = (Node(0, 0), Node(300, 0));
        var shape = Builder.Build(Edge(a, b), a, [b]);
        var figure = Assert.Single(shape.Figures);
        Assert.Equal(new Point2D(100, 25), figure.Start);
        Assert.Equal(new Point2D(300, 25), Assert.IsType<LineSegment2D>(Assert.Single(figure.Segments)).End);
        Assert.Equal(new Point2D(200, 25), shape.LabelCenter);
        Assert.Null(shape.EditHandle);
    }

    [Fact]
    public void Manhattan_UnCoude_ParLeCoinDeLaDirectionDominante()
    {
        var edge = new DiagramEdge { Routing = EdgeRouting.Manhattan };
        Assert.Equal(
            [new Point2D(0, 0), new Point2D(200, 0), new Point2D(200, 50)],
            ManhattanEdgeRouter.GetRoutePoints(edge, new Point2D(0, 0), new Point2D(200, 50)));
        Assert.Equal(
            [new Point2D(0, 0), new Point2D(200, 0)],
            ManhattanEdgeRouter.GetRoutePoints(edge, new Point2D(0, 0), new Point2D(200, 0)));
    }

    [Fact]
    public void Manhattan_DeuxCoudes_PassentParLePointMilieuDecale()
    {
        var edge = new DiagramEdge { Routing = EdgeRouting.Manhattan, ManhattanBendCount = 2, ManhattanPointOffsetX = 0, ManhattanPointOffsetY = 30 };
        Assert.Equal(
            [new Point2D(0, 0), new Point2D(0, 55), new Point2D(200, 55), new Point2D(200, 50)],
            ManhattanEdgeRouter.GetRoutePoints(edge, new Point2D(0, 0), new Point2D(200, 50)));
    }

    [Fact]
    public void Manhattan_DeplacerLaPoignee_PasseADeuxCoudes()
    {
        var (a, b) = (Node(0, 0), Node(300, 100));
        var edge = Edge(a, b);
        edge.Routing = EdgeRouting.Manhattan;
        var adjustment = Builder.DragEditHandle(edge, a, b, new Point2D(200, 120));
        adjustment!.ApplyTo(edge);
        Assert.Equal(2, edge.ManhattanBendCount);
        Assert.Equal(0, edge.ManhattanPointOffsetX);
        Assert.Equal(120 - (25 + 125) / 2d, edge.ManhattanPointOffsetY);
    }

    [Fact]
    public void Spline_SansReglage_EstUneDroiteParametree()
    {
        var (start, end) = (new Point2D(0, 0), new Point2D(300, 0));
        var (first, second) = SplineEdgeRouter.GetBezierControls(start, end, new Point2D(100, 0), new Point2D(200, 0));
        Assert.Equal(100, first.X, 9);
        Assert.Equal(200, second.X, 9);
    }

    [Fact]
    public void Spline_DeplacerLaPoignee_FixeLePointMilieuEtEffaceLesControles()
    {
        var (a, b) = (Node(0, 0), Node(300, 0));
        var edge = Edge(a, b);
        edge.Routing = EdgeRouting.Spline;
        edge.Control1OffsetX = edge.Control1OffsetY = 5;
        Builder.DragEditHandle(edge, a, b, new Point2D(200, 65))!.ApplyTo(edge);
        Assert.Equal((0d, 40d), (edge.SplinePointOffsetX!.Value, edge.SplinePointOffsetY!.Value));
        Assert.Null(edge.Control1OffsetX);

        // Le point milieu de la courbe passe exactement par la poignée.
        var handle = Builder.Build(edge, a, [b]).EditHandle!.Value;
        Assert.Equal(200, handle.X, 9);
        Assert.Equal(65, handle.Y, 9);
    }

    [Fact]
    public void MultiCibles_JonctionA45PourcentEtUneBrancheParCible()
    {
        var source = Node(0, 0);
        var (b, c) = (Node(400, -100), Node(400, 100));
        var junction = MultiTargetGeometry.GetJunction(source, [b, c]);
        Assert.Equal(100 + (450 - 100) * 0.45, junction.X, 9);
        Assert.Equal(25, junction.Y, 9);

        var shape = Builder.Build(Edge(source, b, c), source, [b, c]);
        Assert.Equal(3, shape.Figures.Count);
        Assert.Equal(2, shape.EndArrows.Count);
        Assert.Equal(junction, shape.LabelAnchor);
        Assert.Null(shape.EditHandle);
    }

    [Fact]
    public void MultiCibles_SplineALaCourbureAlternee()
    {
        var (start, end) = (new Point2D(0, 0), new Point2D(100, 0));
        var odd = SplineEdgeRouter.GetBranchControls(start, end, 1);
        var even = SplineEdgeRouter.GetBranchControls(start, end, 2);
        var trunk = SplineEdgeRouter.GetBranchControls(start, end, 0);
        Assert.Equal(12, odd.First.Y, 9);
        Assert.Equal(-12, even.First.Y, 9);
        Assert.Equal(0, trunk.First.Y, 9);
    }

    [Fact]
    public void Fleche_Longueur11EtDemiLargeur5()
    {
        var arrow = ArrowHead.Create(new Point2D(100, 0), new Point2D(0, 0));
        Assert.Equal(new Point2D(100, 0), arrow.Tip);
        Assert.Equal(new Point2D(89, 5), arrow.BaseLeft);
        Assert.Equal(new Point2D(89, -5), arrow.BaseRight);
    }

    [Theory]
    [InlineData(EdgeDirection.None, LineStyle.Solid, false, false)]
    [InlineData(EdgeDirection.Forward, LineStyle.Solid, false, true)]
    [InlineData(EdgeDirection.Both, LineStyle.Dotted, true, true)]
    [InlineData(EdgeDirection.Both, LineStyle.Transparent, false, false)]
    public void Fleches_VisiblesSelonLeSensEtLeTrait(EdgeDirection direction, LineStyle style, bool start, bool end)
    {
        var (a, b) = (Node(0, 0), Node(300, 0));
        var edge = Edge(a, b);
        edge.Direction = direction;
        edge.StrokeStyle = style;
        var shape = Builder.Build(edge, a, [b]);
        Assert.Equal(start, shape.IsStartArrowVisible);
        Assert.Equal(end, shape.AreEndArrowsVisible);
    }

    [Fact]
    public void Libelle_DecalagesBornesSelonLaTangente()
    {
        var (along, perpendicular) = EdgeLabelPlacement.GetDraggedOffsets(
            Vector2D.UnitX, 10, 0, new Vector2D(100, -10));
        Assert.Equal(DiagramEdge.MaximumLabelAlongOffset, along);
        Assert.Equal(-10, perpendicular);
        Assert.Equal(new Point2D(10, 5), EdgeLabelPlacement.GetCenter(new Point2D(0, 0), Vector2D.UnitX, 10, 5));
    }

    [Fact]
    public void Catalogue_RefuseDeuxStrategiesPourLeMemeTrace() =>
        Assert.Throws<ArgumentException>(() => new EdgeRouterCatalog([new StraightEdgeRouter(), new StraightEdgeRouter()]));

    [Fact]
    public void Losange_FigureFermeeAQuatreCoinsArrondis()
    {
        var figure = ShapeOutlines.CreateDiamond(180, 100);
        Assert.True(figure.IsClosed);
        Assert.Equal(8, figure.Segments.Count);
        Assert.Equal(4, figure.Segments.OfType<QuadraticBezierSegment2D>().Count());
    }

    [Fact]
    public void Rectangle_IntersectionBordsInclus()
    {
        var rect = new Rect2D(0, 0, 10, 10);
        Assert.True(rect.IntersectsWith(new Rect2D(10, 10, 5, 5)));
        Assert.False(rect.IntersectsWith(new Rect2D(10.1, 0, 5, 5)));
        Assert.Equal(new Rect2D(2, 3, 4, 1), Rect2D.FromCorners(new Point2D(6, 4), new Point2D(2, 3)));
    }
}
