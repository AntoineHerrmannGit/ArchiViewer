using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Points d’attache d’une forme (<see cref="EdgeAnchor"/>) : le milieu de chaque côté, puis un point tous les
/// <see cref="EdgeAnchor.Spacing"/> pixels de part et d’autre, à l’écart des coins. Un point est là où l’aplomb du
/// rang, parti de l’intérieur de la forme, franchit son contour réel (écart des flèches compris) : un lien fixé y
/// commence ou s’y arrête exactement.
/// </summary>
public static class EdgeAnchorGeometry
{
    /// <summary>Distance gardée entre un point d’attache et le coin de la forme (coin arrondi compris).</summary>
    private const double CornerClearance = ShapeOutlines.RectangleCornerRadius + 2;

    /// <summary>Divisions par deux pour situer le contour (moins d’un centième de pixel).</summary>
    private const int BisectionSteps = 30;

    private static readonly NodeSide[] Sides = [NodeSide.Top, NodeSide.Right, NodeSide.Bottom, NodeSide.Left];

    /// <summary>Direction le long du côté, dans le sens des rangs positifs (vers la droite ou vers le bas).</summary>
    public static Vector2D Tangent(NodeSide side) =>
        side is NodeSide.Top or NodeSide.Bottom ? new Vector2D(1, 0) : new Vector2D(0, 1);

    /// <summary>Plus grand rang qui tient sur ce côté (0 si seul le milieu tient).</summary>
    public static int MaximumSlot(DiagramNode node, NodeSide side)
    {
        ArgumentNullException.ThrowIfNull(node);
        var half = (side is NodeSide.Top or NodeSide.Bottom ? node.Width : node.Height) / 2;
        return Math.Max(0, (int)Math.Floor((half - CornerClearance) / EdgeAnchor.Spacing + 1e-9));
    }

    /// <summary>Le point d’attache, son rang ramené sur le côté s’il n’y tient plus.</summary>
    public static EdgeAnchor Clamp(DiagramNode node, EdgeAnchor anchor)
    {
        var maximum = MaximumSlot(node, anchor.Side);
        return anchor with { Slot = Math.Clamp(anchor.Slot, -maximum, maximum) };
    }

    /// <summary>Décalage du point visé depuis le centre : l’aplomb du rang (rang ramené sur le côté).</summary>
    public static Vector2D Offset(DiagramNode node, EdgeAnchor anchor) =>
        Tangent(anchor.Side) * (Clamp(node, anchor).Slot * EdgeAnchor.Spacing);

    /// <summary>Position du point d’attache, sur le contour de la forme (écart des flèches compris).</summary>
    public static Point2D Point(DiagramNode node, EdgeAnchor anchor)
    {
        var inside = NodeGeometry.GetCenter(node) + Offset(node, anchor);
        var outward = ManhattanPaths.Outward(anchor.Side);
        var (low, high) = (0d, node.Width + node.Height + 100);
        for (var step = 0; step < BisectionSteps; step++)
        {
            var middle = (low + high) / 2;
            if (NodeOutline.Contains(node, inside + outward * middle))
                low = middle;
            else
                high = middle;
        }
        return inside + outward * high;
    }

    /// <summary>Tous les points d’attache de la forme, côté par côté, du milieu vers les coins.</summary>
    public static IReadOnlyList<EdgeAnchor> All(DiagramNode node)
    {
        var anchors = new List<EdgeAnchor>();
        foreach (var side in Sides)
        {
            var maximum = MaximumSlot(node, side);
            anchors.Add(new EdgeAnchor(side, 0));
            for (var slot = 1; slot <= maximum; slot++)
            {
                anchors.Add(new EdgeAnchor(side, -slot));
                anchors.Add(new EdgeAnchor(side, slot));
            }
        }
        return anchors;
    }

    /// <summary>Point d’attache le plus proche de <paramref name="position"/>, s’il est à moins de <paramref name="radius"/>.</summary>
    public static EdgeAnchor? Nearest(DiagramNode node, Point2D position, double radius)
    {
        EdgeAnchor? best = null;
        var bestDistance = radius;
        foreach (var anchor in All(node))
        {
            var distance = (Point(node, anchor) - position).Length;
            if (distance <= bestDistance)
                (best, bestDistance) = (anchor, distance);
        }
        return best;
    }
}
