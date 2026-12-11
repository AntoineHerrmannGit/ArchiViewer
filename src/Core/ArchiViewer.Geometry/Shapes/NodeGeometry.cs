using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes;

/// <summary>Géométrie d’une forme : rectangle englobant, centre et départ des liens.</summary>
public static class NodeGeometry
{
    public static Rect2D GetBounds(DiagramNode node) => new(node.X, node.Y, node.Width, node.Height);

    public static Point2D GetCenter(DiagramNode node) => new(node.X + node.Width / 2, node.Y + node.Height / 2);

    /// <summary>
    /// Départ intérieur d’un lien vers un point de passage : à la verticale du point s’il est au-dessus ou au-dessous
    /// de la forme, à l’horizontale s’il est à gauche ou à droite, sinon le centre. Le tracé est ensuite découpé au
    /// contour (<see cref="Edges.EdgeClipping"/>), si bien que le dernier segment reste perpendiculaire au côté.
    /// </summary>
    public static Point2D GetInnerAttachment(DiagramNode node, Point2D waypoint)
    {
        var center = GetCenter(node);
        var withinX = waypoint.X >= node.X && waypoint.X <= node.X + node.Width;
        var withinY = waypoint.Y >= node.Y && waypoint.Y <= node.Y + node.Height;
        if (withinX && !withinY)
            return new Point2D(waypoint.X, center.Y);
        if (withinY && !withinX)
            return new Point2D(center.X, waypoint.Y);
        return center;
    }
}
