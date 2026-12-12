using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Tracés aplatis des liens et leurs défauts (<see cref="LinkFaults"/>), pour les liens d’un diagramme : les formes
/// communes à deux liens et les extrémités d’un lien sont reconnues par leur identifiant.
/// </summary>
internal static class LinkTraces
{
    /// <summary>Ligne brisée du tracé et son rectangle englobant (null si le tracé est impossible).</summary>
    public static (List<Point2D>? Line, Rect2D? Box) Trace(EdgeShape? shape)
    {
        if (shape is null)
            return (null, null);
        var line = PathFlattening.Flatten(shape.Figure);
        return (line, PolylineMath.GetBounds(line));
    }

    /// <summary>Vrai si les deux liens se croisent hors de leurs formes communes.</summary>
    public static bool Cross(EdgeLink first, List<Point2D> a, Rect2D firstBox, EdgeLink second, List<Point2D> b, Rect2D secondBox)
    {
        if (!firstBox.IntersectsWith(secondBox))
            return false;
        Span<Rect2D> shared = stackalloc Rect2D[2];
        var count = 0;
        if (first.Source.Id == second.Source.Id || first.Source.Id == second.Target.Id)
            shared[count++] = NodeGeometry.GetBounds(first.Source);
        if (first.Target.Id != first.Source.Id && (first.Target.Id == second.Source.Id || first.Target.Id == second.Target.Id))
            shared[count++] = NodeGeometry.GetBounds(first.Target);
        return LinkFaults.Cross(a, firstBox, b, secondBox, shared[..count]);
    }

    /// <summary>Nombre de formes, autres que ses extrémités, sous lesquelles passe le lien.</summary>
    public static int ShapesCrossed(EdgeLink link, List<Point2D> line, Rect2D box, IReadOnlyList<DiagramNode> obstacles)
    {
        var count = 0;
        foreach (var node in obstacles)
        {
            if (node.Id != link.Source.Id && node.Id != link.Target.Id &&
                LinkFaults.FirstSegmentInside(line, box, NodeGeometry.GetBounds(node), node.Shape) >= 0)
                count++;
        }
        return count;
    }
}
