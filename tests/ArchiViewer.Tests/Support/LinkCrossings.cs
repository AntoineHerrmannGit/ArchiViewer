using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Tests.Support;

/// <summary>Croisements de liens comptés comme les optimiseurs : une fois par paire, hors des formes communes.</summary>
public static class LinkCrossings
{
    private const double SharedEndTolerance = 8;

    public static int Count(IReadOnlyList<EdgeLink> links, IReadOnlyList<EdgeShape?> shapes)
    {
        var count = 0;
        for (var first = 0; first < links.Count; first++)
        {
            for (var second = first + 1; second < links.Count; second++)
            {
                if (shapes[first] is not { } a || shapes[second] is not { } b)
                    continue;
                var shared = new[] { links[first].Source, links[first].Target }
                    .Where(node => node.Id == links[second].Source.Id || node.Id == links[second].Target.Id)
                    .DistinctBy(node => node.Id)
                    .Select(NodeGeometry.GetBounds)
                    .ToArray();
                if (Cross(PathFlattening.Flatten(a.Figure), PathFlattening.Flatten(b.Figure), shared))
                    count++;
            }
        }
        return count;
    }

    private static bool Cross(List<ArchiViewer.Geometry.Primitives.Point2D> a, List<ArchiViewer.Geometry.Primitives.Point2D> b,
        ArchiViewer.Geometry.Primitives.Rect2D[] shared)
    {
        for (var i = 1; i < a.Count; i++)
        {
            for (var j = 1; j < b.Count; j++)
            {
                if (Geometry2D.SegmentsCross(a[i - 1], a[i], b[j - 1], b[j], out var crossing) &&
                    !shared.Any(rect => Geometry2D.Contains(rect, crossing, SharedEndTolerance)))
                    return true;
            }
        }
        return false;
    }
}
