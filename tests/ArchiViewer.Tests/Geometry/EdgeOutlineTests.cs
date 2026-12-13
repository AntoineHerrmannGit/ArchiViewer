using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Tests.Geometry;

/// <summary>Extrémités des liens sur le contour réel des formes, à 3 px du bord.</summary>
public sealed class EdgeOutlineTests
{
    private const double Gap = NodeOutline.ArrowGap;

    private static readonly EdgeShapeBuilder Builder = new(EdgeRouterCatalog.CreateDefault());

    private static DiagramNode Node(double x, double y, DiagramShapeKind shape = DiagramShapeKind.Rectangle,
        double width = 100, double height = 50) => new() { X = x, Y = y, Width = width, Height = height, Shape = shape };

    private static (Point2D Start, Point2D End) Ends(DiagramNode source, DiagramNode target, EdgeRouting routing = EdgeRouting.Straight)
    {
        var edge = new DiagramEdge { SourceId = source.Id, TargetId = target.Id, Routing = routing };
        var figure = Builder.Build(edge, source, target).Figure;
        return (figure.Start, figure.Segments[^1].End);
    }

    private static void AssertNear(Point2D expected, Point2D actual, double tolerance = 0.01)
    {
        Assert.True((expected - actual).Length <= tolerance, $"attendu {expected}, obtenu {actual}");
    }

    [Fact]
    public void Ellipse_LeLienSArreteSurLaCourbe_EnDiagonale()
    {
        // Ellipse 100 × 100 centrée en (50, 50) ; lien à 45°.
        var source = Node(0, 0, DiagramShapeKind.Ellipse, 100, 100);
        var target = Node(400, 400, DiagramShapeKind.Rectangle, 100, 100);
        var (start, _) = Ends(source, target);

        var radius = 50 + Gap;
        AssertNear(new Point2D(50 + radius / Math.Sqrt(2), 50 + radius / Math.Sqrt(2)), start);
    }

    [Fact]
    public void Losange_LeLienSArreteSurSonArete()
    {
        // Losange 100 × 100 centré en (50, 50) ; arête x + y = 100 à droite et en bas, lien à 45°.
        var source = Node(0, 0, DiagramShapeKind.Diamond, 100, 100);
        var target = Node(400, 400, DiagramShapeKind.Rectangle, 100, 100);
        var (start, _) = Ends(source, target);

        // Point de l’arête (75, 75), écarté de 3 px perpendiculairement (la diagonale est la normale de l’arête).
        AssertNear(new Point2D(75 + Gap / Math.Sqrt(2), 75 + Gap / Math.Sqrt(2)), start, 0.05);
    }

    [Fact]
    public void Rectangle_CoinArrondi()
    {
        // Lien vers le coin : il s’arrête sur l’arrondi (rayon 14), pas sur le coin invisible.
        var source = Node(0, 0, width: 100, height: 100);
        var target = Node(400, 400, width: 100, height: 100);
        var (start, _) = Ends(source, target);

        var cornerCenter = 100 - ShapeOutlines.RectangleCornerRadius;
        var reach = (ShapeOutlines.RectangleCornerRadius + Gap) / Math.Sqrt(2);
        AssertNear(new Point2D(cornerCenter + reach, cornerCenter + reach), start);
        Assert.True(start.X < 100 + Gap);
    }

    [Fact]
    public void Texte_MargeAutourDuTexte()
    {
        var source = Node(0, 0, DiagramShapeKind.Text);
        var target = Node(400, 0);
        var (start, _) = Ends(source, target);

        AssertNear(new Point2D(100 + NodeOutline.TextMargin + Gap, 25), start);
    }

    [Fact]
    public void Icone_CadreDuLogoEtDuTitre()
    {
        var source = Node(0, 0);
        var target = Node(-10, 300, DiagramShapeKind.Icon, 120, 120);
        var (_, end) = Ends(source, target);

        // Lien vertical, arrêté 3 px au-dessus de la boîte de l’icône (sans arrondi).
        AssertNear(new Point2D(50, 300 - Gap), end);
    }

    [Fact]
    public void Fleche_PointeSurLeContour_OrienteeSelonLeTrace()
    {
        var (a, b) = (Node(0, 0), Node(300, 0, DiagramShapeKind.Ellipse));
        var shape = Builder.Build(new DiagramEdge { SourceId = a.Id, TargetId = b.Id }, a, b);

        AssertNear(new Point2D(300 - Gap, 25), shape.EndArrow.Tip);
        Assert.Equal(300 - Gap - ArrowHead.Length, (shape.EndArrow.BaseLeft.X + shape.EndArrow.BaseRight.X) / 2, 3);
    }

    [Fact]
    public void Courbe_DecoupeeAuxContours_PoigneeSurLaCourbe()
    {
        var (a, b) = (Node(0, 0, DiagramShapeKind.Ellipse), Node(400, 200, DiagramShapeKind.Ellipse));
        var middle = NodeGeometry.GetCenter(a) + (NodeGeometry.GetCenter(b) - NodeGeometry.GetCenter(a)) / 2;
        var edge = new DiagramEdge
        {
            SourceId = a.Id, TargetId = b.Id, Routing = EdgeRouting.Spline, Waypoints = [new DiagramPoint(middle.X, middle.Y - 60)]
        };
        var shape = Builder.Build(edge, a, b);
        var cubic = Assert.IsType<CubicBezierSegment2D>(Assert.Single(shape.Figure.Segments));

        // Les extrémités sont juste hors des formes, sur le bord élargi de l’écart.
        Assert.False(NodeOutline.Contains(a, shape.Figure.Start + (shape.Figure.Start - NodeGeometry.GetCenter(a)) * 0.01));
        Assert.True(NodeOutline.Contains(a, shape.Figure.Start + (NodeGeometry.GetCenter(a) - shape.Figure.Start) * 0.01));
        Assert.True(NodeOutline.Contains(b, cubic.End + (NodeGeometry.GetCenter(b) - cubic.End) * 0.01));

        // La poignée, sur le point de passage, reste sur la courbe dessinée.
        var handle = Assert.Single(shape.EditHandles).Position;
        var nearest = Enumerable.Range(0, 1001)
            .Select(step => BezierMath.GetCubicPointAndTangent(shape.Figure.Start, cubic.Control1, cubic.Control2, cubic.End, step / 1000d).Position)
            .Min(point => (point - handle).Length);
        Assert.True(nearest < 0.5, $"poignée à {nearest} px de la courbe");
    }

    [Fact]
    public void Manhattan_DernierSegmentPerpendiculaireAuCote()
    {
        // Cible en bas à droite : départ vertical du milieu du bas de la source, arrivée verticale au milieu du haut
        // de la cible.
        var (a, b) = (Node(0, 0), Node(400, 300));
        var shape = Builder.Build(new DiagramEdge { SourceId = a.Id, TargetId = b.Id, Routing = EdgeRouting.Manhattan }, a, b);
        var points = PathFlattening.Flatten(shape.Figure);

        AssertNear(new Point2D(a.Width / 2, a.Height + Gap), points[0]);
        AssertNear(new Point2D(400 + b.Width / 2, 300 - Gap), points[^1]);
        Assert.Equal(points[^2].X, points[^1].X, 9);
    }

    [Fact]
    public void PointsDePassage_DepartsAAngleDroit_SurLeVraiContour()
    {
        var (a, b) = (Node(0, 0, DiagramShapeKind.Ellipse, 100, 100), Node(0, 400, DiagramShapeKind.Ellipse, 100, 100));
        var edge = new DiagramEdge
        {
            SourceId = a.Id, TargetId = b.Id, Routing = EdgeRouting.Manhattan,
            Waypoints = [new DiagramPoint(80, 200), new DiagramPoint(80, 300)]
        };
        var points = PathFlattening.Flatten(Builder.Build(edge, a, b).Figure);

        // Verticale x = 80 : elle sort de l’ellipse sur sa courbe, plus haut que le bas du rectangle englobant.
        Assert.Equal(80, points[0].X, 9);
        var y = 50 + (50 + Gap) * Math.Sqrt(1 - Math.Pow(30 / (50 + Gap), 2));
        Assert.Equal(y, points[0].Y, 2);
        Assert.True(points[0].Y < 100);
    }

    [Fact]
    public void FormesQuiSeChevauchent_TraceGardeEntier()
    {
        var (a, b) = (Node(0, 0), Node(10, 0));
        var shape = Builder.Build(new DiagramEdge { SourceId = a.Id, TargetId = b.Id }, a, b);

        AssertNear(NodeGeometry.GetCenter(a), shape.Figure.Start);
    }
}
