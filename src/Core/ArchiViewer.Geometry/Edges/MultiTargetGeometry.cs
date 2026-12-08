using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>Géométrie propre aux liens multi-cibles.</summary>
public static class MultiTargetGeometry
{
    /// <summary>Part du chemin entre le contour de la source et le centre moyen des cibles où se trouve la jonction.</summary>
    public const double JunctionRatio = 0.45;

    /// <summary>Point où le tronc se divise en branches.</summary>
    public static Point2D GetJunction(DiagramNode source, IReadOnlyList<DiagramNode> targets)
    {
        var averageTargetCenter = new Point2D(
            targets.Average(target => target.X + target.Width / 2),
            targets.Average(target => target.Y + target.Height / 2));
        var sourceBoundary = NodeGeometry.GetConnectionPoint(source, averageTargetCenter);
        return new Point2D(
            sourceBoundary.X + (averageTargetCenter.X - sourceBoundary.X) * JunctionRatio,
            sourceBoundary.Y + (averageTargetCenter.Y - sourceBoundary.Y) * JunctionRatio);
    }
}
