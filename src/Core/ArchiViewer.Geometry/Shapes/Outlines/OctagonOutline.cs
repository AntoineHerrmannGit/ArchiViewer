using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Octogone (le panneau « STOP ») : régulier quand la forme est carrée.</summary>
public sealed class OctagonOutline : ProportionalOutline
{
    /// <summary>Retrait des coins : 1 / (2 + √2), pour huit côtés égaux dans un carré.</summary>
    private static readonly double Corner = 1 / (2 + Math.Sqrt(2));

    protected override PathFigure2D CreateRawFigure() => Polygon(
        new Point2D(Corner, 0), new Point2D(1 - Corner, 0), new Point2D(1, Corner), new Point2D(1, 1 - Corner),
        new Point2D(1 - Corner, 1), new Point2D(Corner, 1), new Point2D(0, 1 - Corner), new Point2D(0, Corner));
}
