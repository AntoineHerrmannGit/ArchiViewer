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

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target) =>
        new() { SourceId = source.Id, TargetId = target.Id };

    [Fact]
    public void LienDroit_RelieLesContoursEtPlaceLeLibelleAuMilieu()
    {
        var (a, b) = (Node(0, 0), Node(300, 0));
        var shape = Builder.Build(Edge(a, b), a, b);
        var figure = shape.Figure;
        // Écart de 3 px avant chaque contour.
        Assert.Equal(103, figure.Start.X, 3);
        Assert.Equal(297, Assert.IsType<LineSegment2D>(Assert.Single(figure.Segments)).End.X, 3);
        Assert.Equal(25, figure.Start.Y, 9);
        Assert.Equal(new Point2D(200, 25), shape.LabelCenter);
        Assert.Empty(shape.EditHandles);
    }

    [Fact]
    public void ManhattanAutomatique_EnBiais_UnCoinDansLaDirectionDominante()
    {
        var (a, b) = (new Rect2D(0, 0, 100, 50), new Rect2D(300, 100, 100, 50));
        Assert.Equal([new Point2D(350, 25)], ManhattanEdgeRouter.GetAutomaticWaypoints(a.Center, b.Center, a, b));
    }

    [Fact]
    public void ManhattanAutomatique_FaceAFace_DeuxCoinsAuMilieuDeLEspace()
    {
        var a = new Rect2D(0, 0, 100, 50);
        var below = new Rect2D(40, 200, 100, 50);
        Assert.Equal([new Point2D(50, 125), new Point2D(90, 125)], ManhattanEdgeRouter.GetAutomaticWaypoints(a.Center, below.Center, a, below));

        var aligned = new Rect2D(0, 200, 100, 50);
        Assert.Equal([new Point2D(50, 125)], ManhattanEdgeRouter.GetAutomaticWaypoints(a.Center, aligned.Center, a, aligned));

        var beside = new Rect2D(300, 20, 100, 50);
        Assert.Equal([new Point2D(200, 25), new Point2D(200, 45)], ManhattanEdgeRouter.GetAutomaticWaypoints(a.Center, beside.Center, a, beside));
    }

    [Fact]
    public void Manhattan_UnePoigneeParSegmentVisible()
    {
        var (a, b) = (Node(0, 0), Node(40, 200));
        var edge = Edge(a, b);
        edge.Routing = EdgeRouting.Manhattan;

        var handles = Builder.Build(edge, a, b).EditHandles;

        Assert.Equal([0, 1, 2], handles.Select(handle => handle.Index));
        Assert.Equal(new Point2D(70, 125), handles[1].Position);
        Assert.Equal(50, handles[0].Position.X, 9);
        Assert.InRange(handles[0].Position.Y, 50, 125);
    }

    [Fact]
    public void Manhattan_DeplacerUnSegment_GardeLeNombreDePoints()
    {
        var (a, b) = (Node(0, 0), Node(40, 200));
        var edge = Edge(a, b);
        edge.Routing = EdgeRouting.Manhattan;

        // Le segment du milieu monte ou descend.
        Assert.Equal([new Point2D(50, 150), new Point2D(90, 150)], Builder.DragEditHandle(edge, a, b, 1, new Point2D(0, 150)));

        // Un segment relié à la source reste en face d’elle, à 8 px de son coin.
        Assert.Equal([new Point2D(92, 125), new Point2D(90, 125)], Builder.DragEditHandle(edge, a, b, 0, new Point2D(500, 0)));
        Assert.Null(Builder.DragEditHandle(edge, a, b, 3, new Point2D(0, 0)));
    }

    [Fact]
    public void Manhattan_PointsReglesSuivis()
    {
        var (a, b) = (Node(0, 0), Node(40, 200));
        var edge = Edge(a, b);
        edge.Routing = EdgeRouting.Manhattan;
        edge.Waypoints = [new DiagramPoint(30, 160), new DiagramPoint(60, 160)];

        var points = Builder.Build(edge, a, b).Figure.GetControlPolygon().ToArray();

        Assert.Equal(new Point2D(30, 50 + NodeOutline.ArrowGap), points[0]);
        Assert.Equal([new Point2D(30, 160), new Point2D(60, 160)], points[1..3]);
        Assert.Equal(new Point2D(60, 200 - NodeOutline.ArrowGap), points[3]);
    }

    [Fact]
    public void Spline_Automatique_UnPointAuMilieu_CourbeDroite()
    {
        var (a, b) = (Node(0, 0), Node(300, 0));
        var edge = Edge(a, b);
        edge.Routing = EdgeRouting.Spline;

        var shape = Builder.Build(edge, a, b);

        Assert.Equal(new Point2D(200, 25), Assert.Single(shape.EditHandles).Position);
        Assert.All(shape.Figure.GetControlPolygon(), point => Assert.Equal(25, point.Y, 9));
    }

    [Fact]
    public void Spline_LaCourbePasseParChaquePoint()
    {
        var (a, b) = (Node(0, 0), Node(500, 0));
        var edge = Edge(a, b);
        edge.Routing = EdgeRouting.Spline;
        edge.Waypoints = [.. Builder.DragEditHandle(edge, a, b, 0, new Point2D(200, 65))!.Select(point => new DiagramPoint(point.X, point.Y))];
        Assert.Equal([new DiagramPoint(200, 65)], edge.Waypoints);
        AssertPassesThrough(Builder.Build(edge, a, b).Figure, new Point2D(200, 65));

        edge.Waypoints = [new(180, 90), new(300, -40 + 50), new(420, 80)];
        var figure = Builder.Build(edge, a, b).Figure;
        Assert.Equal(4, figure.Segments.Count);
        foreach (var point in edge.Waypoints)
            AssertPassesThrough(figure, new Point2D(point.X, point.Y));
    }

    private static void AssertPassesThrough(PathFigure2D figure, Point2D point)
    {
        var (start, distance) = (figure.Start, double.MaxValue);
        foreach (var cubic in figure.Segments.Cast<CubicBezierSegment2D>())
        {
            for (var step = 0; step <= 2000; step++)
            {
                var onCurve = BezierMath.GetCubicPointAndTangent(start, cubic.Control1, cubic.Control2, cubic.End, step / 2000d).Position;
                distance = Math.Min(distance, (onCurve - point).Length);
            }
            start = cubic.End;
        }
        Assert.True(distance < 0.5, $"la courbe passe à {distance} px de {point}");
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
        var shape = Builder.Build(edge, a, b);
        Assert.Equal(start, shape.IsStartArrowVisible);
        Assert.Equal(end, shape.IsEndArrowVisible);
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
