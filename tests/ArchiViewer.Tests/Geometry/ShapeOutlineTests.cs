using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Geometry.Shapes.Outlines;

namespace ArchiViewer.Tests.Geometry;

/// <summary>Catalogue des contours : chaque type de forme a le sien, cohérent avec sa manière d’être dessiné.</summary>
public sealed class ShapeOutlineTests
{
    public static TheoryData<DiagramShapeKind> AllShapes()
    {
        var data = new TheoryData<DiagramShapeKind>();
        foreach (var shape in Enum.GetValues<DiagramShapeKind>())
            data.Add(shape);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllShapes))]
    public void Chaque_type_de_forme_a_un_contour_dessinable(DiagramShapeKind shape)
    {
        var outline = ShapeOutlines.For(shape);

        var figure = outline.CreateFigure(180, 100);
        if (outline.Drawing == OutlineDrawing.Path)
        {
            Assert.NotNull(figure);
            Assert.True(figure.IsClosed);
        }
        else
        {
            Assert.Null(figure);
        }
    }

    [Theory]
    [MemberData(nameof(AllShapes))]
    public void Le_centre_est_dans_le_contour_et_un_point_lointain_dehors(DiagramShapeKind shape)
    {
        var outline = ShapeOutlines.For(shape);

        Assert.True(outline.Contains(90, 50, 0, 0));
        Assert.False(outline.Contains(90, 50, 200, 0));
        Assert.True(outline.SegmentEntersUnit(-2, 0, 2, 0));
        Assert.False(outline.SegmentEntersUnit(-2, 1.5, 2, 1.5));
    }

    [Theory]
    [MemberData(nameof(AllShapes))]
    public void La_sortie_exacte_d_une_droite_est_sur_le_contour(DiagramShapeKind shape)
    {
        var outline = ShapeOutlines.For(shape);
        var node = new DiagramNode { Shape = shape, X = 0, Y = 0, Width = 180, Height = 100 };
        var inside = new Point2D(90, 50);
        var outside = new Point2D(400, 170);

        var exit = NodeOutline.LineExit(node, inside, outside);

        if (exit is not { } t)
            return; // pas de calcul exact : dichotomie, testée par la coupe des liens
        var before = inside + (outside - inside) * (t - 0.001);
        var after = inside + (outside - inside) * (t + 0.001);
        Assert.True(NodeOutline.Contains(node, before));
        Assert.False(NodeOutline.Contains(node, after));
    }

    [Fact]
    public void Le_losange_garde_son_trace_arrondi()
    {
        var figure = ShapeOutlines.CreateDiamond(180, 100);

        var points = PathFlattening.Flatten(figure);
        Assert.All(points, point => Assert.InRange(point.X, 0, 180));
        Assert.All(points, point => Assert.InRange(point.Y, 0, 100));
    }
}
