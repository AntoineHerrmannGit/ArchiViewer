using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes;

/// <summary>Géométrie d’une forme : rectangle englobant, centre et points de connexion.</summary>
public static class NodeGeometry
{
    public static Rect2D GetBounds(DiagramNode node) => new(node.X, node.Y, node.Width, node.Height);

    public static Point2D GetCenter(DiagramNode node) => new(node.X + node.Width / 2, node.Y + node.Height / 2);

    /// <summary>Point de connexion vers une autre forme, sur le rectangle englobant.</summary>
    public static Point2D GetConnectionPoint(DiagramNode node, DiagramNode other) =>
        GetConnectionPoint(node, GetCenter(other));

    /// <summary>Intersection du rectangle englobant avec la demi-droite du centre vers <paramref name="otherCenter"/>.</summary>
    public static Point2D GetConnectionPoint(DiagramNode node, Point2D otherCenter)
    {
        var centerX = node.X + node.Width / 2;
        var centerY = node.Y + node.Height / 2;
        var dx = otherCenter.X - centerX;
        var dy = otherCenter.Y - centerY;
        if (dx == 0 && dy == 0)
            return new Point2D(centerX, centerY);

        var scaleX = dx == 0 ? double.PositiveInfinity : node.Width / 2 / Math.Abs(dx);
        var scaleY = dy == 0 ? double.PositiveInfinity : node.Height / 2 / Math.Abs(dy);
        var scale = Math.Min(scaleX, scaleY);
        return new Point2D(centerX + dx * scale, centerY + dy * scale);
    }

    /// <summary>
    /// Raccord orthogonal vers un point de passage : à la verticale du point s’il est au-dessus ou au-dessous de la
    /// forme, à l’horizontale s’il est à gauche ou à droite ; sinon, le point de connexion habituel.
    /// </summary>
    public static Point2D GetOrthogonalAttachment(DiagramNode node, Point2D waypoint)
    {
        var withinX = waypoint.X >= node.X && waypoint.X <= node.X + node.Width;
        var withinY = waypoint.Y >= node.Y && waypoint.Y <= node.Y + node.Height;
        if (withinX && !withinY)
            return new Point2D(waypoint.X, waypoint.Y < node.Y ? node.Y : node.Y + node.Height);
        if (withinY && !withinX)
            return new Point2D(waypoint.X < node.X ? node.X : node.X + node.Width, waypoint.Y);
        return GetConnectionPoint(node, waypoint);
    }
}
