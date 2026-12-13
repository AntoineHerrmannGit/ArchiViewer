using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Tests.Geometry;

/// <summary>Segment trop près d’une forme : à moins de la marge de son contour, quelle que soit la forme.</summary>
public sealed class SegmentNearShapeTests
{
    private static readonly Rect2D Bounds = new(0, 0, 160, 80);

    [Theory]
    [InlineData(DiagramShapeKind.Rectangle)]
    [InlineData(DiagramShapeKind.Ellipse)]
    [InlineData(DiagramShapeKind.Diamond)]
    public void SegmentHorizontal_SousLaForme_SeulementEnDecaDeLaMarge(DiagramShapeKind shape)
    {
        // Bas de la forme (pointe du losange, bas de l’ellipse) à y = 80. La pointe du losange agrandi reste aiguë :
        // elle descend à 80 + 12 × √(80² + 40²) / 80 ≈ 93,4.
        Assert.True(Geometry2D.SegmentNearShape(new Point2D(-50, 91), new Point2D(210, 91), Bounds, shape, 12));
        Assert.False(Geometry2D.SegmentNearShape(new Point2D(-50, 95), new Point2D(210, 95), Bounds, shape, 12));
    }

    [Fact]
    public void Losange_CoteObliqueRepousseDeLaMargeExactement()
    {
        // Côté supérieur droit : de (80, 0) à (160, 40). Normale extérieure (1, 2) / √5. Un segment parallèle à ce
        // côté, décalé de 11 px puis de 13 px vers l’extérieur.
        var normal = new Point2D(1 / Math.Sqrt(5), -2 / Math.Sqrt(5));
        Point2D Shift(Point2D point, double distance) => new(point.X + normal.X * distance, point.Y + normal.Y * distance);
        var (from, to) = (new Point2D(100, 10), new Point2D(140, 30));

        Assert.True(Geometry2D.SegmentNearShape(Shift(from, 11), Shift(to, 11), Bounds, DiagramShapeKind.Diamond, 12));
        Assert.False(Geometry2D.SegmentNearShape(Shift(from, 13), Shift(to, 13), Bounds, DiagramShapeKind.Diamond, 12));
    }

    [Fact]
    public void SegmentQuiTraverse_EstTropPres()
    {
        Assert.True(Geometry2D.SegmentNearShape(new Point2D(-50, 40), new Point2D(210, 40), Bounds, DiagramShapeKind.Rectangle, 12));
    }
}
