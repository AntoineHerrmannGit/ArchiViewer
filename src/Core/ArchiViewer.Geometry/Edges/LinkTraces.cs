using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Tracés aplatis des liens et leurs défauts, comptés comme les optimiseurs : deux liens se croisent hors des formes
/// qu’ils partagent ; un lien passe sous une forme qui n’est pas une de ses extrémités (contour réduit de 2 px).
/// </summary>
internal static class LinkTraces
{
    /// <summary>Distance à une forme commune en deçà de laquelle un croisement est ignoré.</summary>
    private const double SharedEndTolerance = 8;

    /// <summary>Réduction du contour d’une forme : un lien qui la frôle ne passe pas dessous.</summary>
    private const double ShapeInset = 2;

    /// <summary>Ligne brisée du tracé et son rectangle englobant (null si le tracé est impossible).</summary>
    public static (List<Point2D>? Line, Rect2D? Box) Trace(EdgeShape? shape)
    {
        if (shape is null)
            return (null, null);
        var line = PathFlattening.Flatten(shape.Figure);
        Rect2D? box = null;
        foreach (var point in line)
            box = box is { } current ? current.Union(point) : new Rect2D(point.X, point.Y, 0, 0);
        return (line, box);
    }

    /// <summary>Vrai si les deux liens se croisent hors de leurs formes communes.</summary>
    public static bool Cross(EdgeLink first, List<Point2D> a, Rect2D firstBox, EdgeLink second, List<Point2D> b, Rect2D secondBox)
    {
        if (!firstBox.IntersectsWith(secondBox))
            return false;
        var shared = new[] { first.Source, first.Target }
            .Where(node => node.Id == second.Source.Id || node.Id == second.Target.Id)
            .DistinctBy(node => node.Id)
            .Select(NodeGeometry.GetBounds)
            .ToArray();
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

    /// <summary>Nombre de formes, autres que ses extrémités, sous lesquelles passe le lien.</summary>
    public static int ShapesCrossed(EdgeLink link, List<Point2D> line, Rect2D box, IReadOnlyList<DiagramNode> obstacles)
    {
        var count = 0;
        foreach (var node in obstacles)
        {
            if (node.Id == link.Source.Id || node.Id == link.Target.Id)
                continue;
            var bounds = NodeGeometry.GetBounds(node);
            if (!box.IntersectsWith(bounds))
                continue;
            for (var index = 1; index < line.Count; index++)
            {
                if (Geometry2D.SegmentEntersShape(line[index - 1], line[index], bounds, node.Shape, ShapeInset))
                {
                    count++;
                    break;
                }
            }
        }
        return count;
    }
}
