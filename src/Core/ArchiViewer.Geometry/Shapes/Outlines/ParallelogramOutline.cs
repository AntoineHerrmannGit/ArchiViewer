using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Parallélogramme penché vers la droite (données, entrée et sortie).</summary>
public sealed class ParallelogramOutline : ProportionalOutline
{
    private const double Slant = 0.2;

    protected override PathFigure2D CreateRawFigure() => Polygon(
        new Point2D(Slant, 0), new Point2D(1, 0), new Point2D(1 - Slant, 1), new Point2D(0, 1));
}
