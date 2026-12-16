using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Tests.Geometry;

/// <summary>Formes dessinées par un tracé proportionnel : triangle, hexagone, octogone, parallélogramme, cylindre, document, nuage.</summary>
public sealed class ProportionalOutlineTests
{
    public static TheoryData<DiagramShapeKind> Shapes() =>
    [
        DiagramShapeKind.Triangle, DiagramShapeKind.Hexagon, DiagramShapeKind.Octagon, DiagramShapeKind.Parallelogram,
        DiagramShapeKind.Cylinder, DiagramShapeKind.Document, DiagramShapeKind.Cloud
    ];

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Le_trace_touche_les_quatre_cotes_de_la_forme(DiagramShapeKind shape)
    {
        var points = PathFlattening.Flatten(ShapeOutlines.For(shape).CreateFigure(200, 100)!);

        Assert.Equal(0, points.Min(point => point.X), 6);
        Assert.Equal(200, points.Max(point => point.X), 6);
        Assert.Equal(0, points.Min(point => point.Y), 6);
        Assert.Equal(100, points.Max(point => point.Y), 6);
    }

    [Fact]
    public void Octogone_regulier_dans_un_carre()
    {
        var points = PathFlattening.Flatten(ShapeOutlines.For(DiagramShapeKind.Octagon).CreateFigure(100, 100)!);
        var sides = points.Zip(points.Skip(1).Append(points[0])).Select(pair => (pair.Second - pair.First).Length).Where(length => length > 0).ToArray();

        Assert.Equal(8, sides.Length);
        Assert.All(sides, side => Assert.Equal(sides[0], side, 6));
    }

    [Fact]
    public void Seul_le_cylindre_a_un_trait_interieur()
    {
        Assert.Single(ShapeOutlines.For(DiagramShapeKind.Cylinder).CreateDetails(120, 100));
        Assert.Empty(ShapeOutlines.For(DiagramShapeKind.Triangle).CreateDetails(120, 100));
    }

    [Fact]
    public void Un_lien_qui_passe_dans_le_coin_vide_du_triangle_ne_passe_pas_sous_lui()
    {
        var bounds = new Rect2D(0, 0, 200, 100);
        var from = new Point2D(-50, 20);
        var to = new Point2D(40, 20);

        Assert.False(Geometry2D.SegmentEntersShape(from, to, bounds, DiagramShapeKind.Triangle, 2));
        Assert.True(Geometry2D.SegmentEntersShape(from, to, bounds, DiagramShapeKind.Rectangle, 2));
        Assert.True(Geometry2D.SegmentEntersShape(new Point2D(-50, 80), new Point2D(250, 80), bounds, DiagramShapeKind.Triangle, 2));
    }

    [Fact]
    public void Un_lien_proche_du_cote_oblique_est_trop_pres()
    {
        var bounds = new Rect2D(0, 0, 200, 100);
        // Côté gauche du triangle : de (100, 0) à (0, 100) ; normale vers l’extérieur (−1, −1) / √2.
        var shift = new Vector2D(-1, -1) / Math.Sqrt(2);
        var from = new Point2D(100, 0) + shift * 8 + new Vector2D(0.5, -0.5) * 40;
        var to = new Point2D(0, 100) + shift * 8 - new Vector2D(0.5, -0.5) * 40;

        Assert.True(Geometry2D.SegmentNearShape(from, to, bounds, DiagramShapeKind.Triangle, 12));
        Assert.False(Geometry2D.SegmentNearShape(from + shift * 80, to + shift * 80, bounds, DiagramShapeKind.Triangle, 12));
    }

    [Fact]
    public void Le_lien_s_arrete_au_contour_du_nuage()
    {
        var node = new DiagramNode { Shape = DiagramShapeKind.Cloud, X = 0, Y = 0, Width = 200, Height = 120 };

        Assert.True(NodeOutline.Contains(node, new Point2D(100, 60)));
        Assert.False(NodeOutline.Contains(node, new Point2D(2, 2)));
    }
}
