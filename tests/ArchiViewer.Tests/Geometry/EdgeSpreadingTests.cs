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
        var (a, b) = (Node(0, 0, 100, 100), Node(300, 0, 100, 100));
        var shapes = BuildAll((Edge(a, b), a, b), (Edge(a, b), a, b));

        // L’un sur le point attracteur (y = 50), l’autre à 32 px de lui, dans le même ordre aux deux bouts.
        Assert.Equal(50, shapes[0].Figure.Start.Y, 6);
        Assert.Equal(50, End(shapes[0]).Y, 6);
        Assert.Equal(50 + EdgeEndSpreading.Attraction, shapes[1].Figure.Start.Y, 6);
        Assert.Equal(50 + EdgeEndSpreading.Attraction, End(shapes[1]).Y, 6);
    }

    [Fact]
    public void Manhattan_Ecartes()
    {
        // Deux sources loin en dessous, à gauche et à droite : leurs liens arriveraient tous deux au milieu du bas de
        // la cible. Celui de gauche reste sur le point attracteur, l’autre est à 32 px à droite.
        var target = Node(0, 0, 200, 100);
        var (left, right) = (Node(-150, 400), Node(250, 400));
        var shapes = BuildAll(
            (Edge(left, target, EdgeRouting.Manhattan), left, target),
            (Edge(right, target, EdgeRouting.Manhattan), right, target));

        Assert.Equal(new Point2D(100, 100 + Gap), Round(End(shapes[0])));
        Assert.Equal(new Point2D(132, 100 + Gap), Round(End(shapes[1])));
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
    public void CoteTropCourt_LiensConfondusAuPointAttracteur()
    {
        // Côté de 40 px : 20 − 16 (coin arrondi) = 4 px de part et d’autre du centre, pas de place à 32 px : les trois
        // liens se confondent exactement au milieu plutôt que d’arriver presque au même endroit.
        var (a, b) = (Node(0, 0, 100, 40), Node(300, 0, 100, 40));
        var shapes = BuildAll((Edge(a, b), a, b), (Edge(a, b), a, b), (Edge(a, b), a, b));
        Assert.Equal([20d, 20d, 20d], shapes.Select(shape => Math.Round(shape.Figure.Start.Y, 6)));
    }

    [Fact]
    public void QuatreLiens_PlacesLesPlusProchesDuPointAttracteur()
    {
        // Côté de 200 px (84 px utiles de part et d’autre) : places prises dans l’ordre 0, +32, −32, +64. Aucun lien
        // n’est entre le milieu et 32 px.
        var (a, b) = (Node(0, 0, 100, 200), Node(300, 0, 100, 200));
        var shapes = BuildAll((Edge(a, b), a, b), (Edge(a, b), a, b), (Edge(a, b), a, b), (Edge(a, b), a, b));
        Assert.Equal([68d, 100d, 132d, 164d], shapes.Select(shape => Math.Round(shape.Figure.Start.Y, 6)).Order());
    }

    [Fact]
    public void ManhattanAuxCoinsRegles_Fixe_LesAutresLEvitent()
    {
        // Le lien Manhattan réglé part du milieu du bas de la source (x = 50) et ne bouge pas ; le lien droit, qui
        // partirait du même point, prend la place libre la plus proche, à 32 px.
        var (a, b) = (Node(0, 0), Node(0, 300));
        var routed = Edge(a, b, EdgeRouting.Manhattan);
        routed.Waypoints = [new DiagramPoint(50, 200)];
        var shapes = BuildAll((routed, a, b), (Edge(a, b), a, b));
        Assert.True(shapes[0].EndOffsets.IsNone);
        Assert.Equal(32, shapes[1].EndOffsets.Source.Length, 6);
        Assert.Equal(32, shapes[1].EndOffsets.Target.Length, 6);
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

    /// <summary>Coordonnée y de la piste horizontale d’un lien Manhattan en Z (son plus long segment horizontal).</summary>
    private static double TrackY(EdgeShape shape)
    {
        var points = shape.Figure.GetControlPolygon().ToArray();
        return Enumerable.Range(1, points.Length - 1)
            .Where(index => Math.Abs(points[index].Y - points[index - 1].Y) < 1e-6)
            .MaxBy(index => Math.Abs(points[index].X - points[index - 1].X)) is var best
            ? points[best].Y
            : double.NaN;
    }

    [Fact]
    public void ManhattanVersDeuxCibles_PistesSepareesSansCroisement()
    {
        // Deux cibles en bas à gauche : les deux pistes seraient au milieu de l’espace (y = 175). Elles sont séparées
        // de 28 px ; le lien qui va le plus loin prend la piste la plus proche de la source, pour ne pas croiser la
        // jambe de l’autre.
        var source = Node(400, 0);
        var (far, near) = (Node(0, 300), Node(200, 300));
        var shapes = BuildAll(
            (Edge(source, near, EdgeRouting.Manhattan), source, near),
            (Edge(source, far, EdgeRouting.Manhattan), source, far));

        Assert.Equal(189, TrackY(shapes[0]), 6);
        Assert.Equal(161, TrackY(shapes[1]), 6);
    }

    [Fact]
    public void ManhattanPisteReglee_Fixe_LAutreLaContourne()
    {
        // La piste réglée (y = 175) ne bouge pas. L’autre lien prend la place libre la plus proche qui ne la croise
        // pas : au-dessus (147), sa jambe passant à gauche du coin réglé.
        var source = Node(400, 0);
        var (far, near) = (Node(0, 300), Node(200, 300));
        var routed = Edge(source, near, EdgeRouting.Manhattan);
        routed.Waypoints = [new DiagramPoint(470, 175), new DiagramPoint(250, 175)];
        var shapes = BuildAll((routed, source, near), (Edge(source, far, EdgeRouting.Manhattan), source, far));

        Assert.Equal(175, TrackY(shapes[0]), 6);
        Assert.Equal(147, TrackY(shapes[1]), 6);
        Assert.Equal(0, shapes[0].EndOffsets.Track);
    }

    private static Point2D Round(Point2D point) => new(Math.Round(point.X, 6), Math.Round(point.Y, 6));
}
