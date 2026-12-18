using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Tests.Geometry;

/// <summary>Liens superposés : deux liens dont l’un court sur l’autre, défaut que les croisements ne voient pas.</summary>
public sealed class LinkOverlapTests
{
    private static Point2D P(double x, double y) => new(x, y);

    private static bool Overlap(Point2D[] first, Point2D[] second, params Rect2D[] shared) =>
        LinkFaults.Overlap(first, PolylineMath.GetBounds(first)!.Value, second, PolylineMath.GetBounds(second)!.Value, shared);

    [Fact]
    public void SegmentsConfondus_LongueurDeLaPartieCommune()
    {
        var length = Geometry2D.SegmentsOverlap(P(0, 0), P(0, 300), P(0, 100), P(0, 500), 12, out var middle);

        Assert.Equal(200, length, 6);
        Assert.Equal(P(0, 200), middle);
    }

    [Fact]
    public void SegmentsParalleles_SuperposesEnDecaDeLEcart()
    {
        Assert.Equal(300, Geometry2D.SegmentsOverlap(P(0, 0), P(0, 300), P(9, 0), P(9, 300), 12, out _), 6);
        Assert.Equal(0, Geometry2D.SegmentsOverlap(P(0, 0), P(0, 300), P(16, 0), P(16, 300), 12, out _));
    }

    [Fact]
    public void SegmentsPerpendiculairesOuBoutABout_PasDeSuperposition()
    {
        Assert.Equal(0, Geometry2D.SegmentsOverlap(P(0, 0), P(0, 300), P(-50, 100), P(50, 100), 12, out _));
        Assert.Equal(0, Geometry2D.SegmentsOverlap(P(0, 0), P(0, 300), P(0, 300), P(0, 500), 12, out _));
    }

    [Fact]
    public void DeuxLiensQuiLongentLaMemePiste_SeSuperposent()
    {
        // Le cas de la démo : deux liens Manhattan partent du même côté et descendent sur la même piste.
        Point2D[] administration = [P(100, 100), P(60, 100), P(60, 400), P(200, 400)];
        Point2D[] authentification = [P(100, 130), P(69, 130), P(69, 500), P(300, 500)];

        Assert.True(Overlap(administration, authentification, new Rect2D(100, 80, 180, 100)));
    }

    [Fact]
    public void PistesEcartees_OuPartieCommunePresDUneFormeCommune_PasDeSuperposition()
    {
        Point2D[] first = [P(100, 100), P(60, 100), P(60, 400)];
        Point2D[] spread = [P(100, 130), P(32, 130), P(32, 500)];
        // Deux liens qui arrivent au même point de la forme commune : la partie commune est contre la forme.
        Point2D[] joined = [P(0, 104), P(100, 104)];
        Point2D[] other = [P(90, 100), P(100, 100)];

        Assert.False(Overlap(first, spread));
        Assert.False(Overlap(other, joined, new Rect2D(100, 80, 180, 100)));
    }
}
