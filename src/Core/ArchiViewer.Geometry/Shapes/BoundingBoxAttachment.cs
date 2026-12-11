using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes;

/// <summary>
/// Extrémités d’un lien sur le rectangle englobant de ses formes : le calcul d’avant le contour réel. Il ne sert plus
/// au dessin, mais au tracé de recherche de l’optimiseur (<see cref="Edges.SearchEdgeShapeBuilder"/>), dont les
/// heuristiques raisonnent sur des liens proches de la droite entre les centres.
/// </summary>
public static class BoundingBoxAttachment
{
    /// <summary>Intersection du rectangle englobant avec la demi-droite du centre vers <paramref name="otherCenter"/>.</summary>
    public static Point2D GetConnectionPoint(DiagramNode node, Point2D otherCenter)
    {
        ArgumentNullException.ThrowIfNull(node);
        var center = NodeGeometry.GetCenter(node);
        var dx = otherCenter.X - center.X;
        var dy = otherCenter.Y - center.Y;
        if (dx == 0 && dy == 0)
            return center;

        var scaleX = dx == 0 ? double.PositiveInfinity : node.Width / 2 / Math.Abs(dx);
        var scaleY = dy == 0 ? double.PositiveInfinity : node.Height / 2 / Math.Abs(dy);
        var scale = Math.Min(scaleX, scaleY);
        return new Point2D(center.X + dx * scale, center.Y + dy * scale);
    }

    /// <summary>
    /// Raccord orthogonal vers un point de passage : à la verticale du point s’il est au-dessus ou au-dessous de la
    /// forme, à l’horizontale s’il est à gauche ou à droite ; sinon, le point de connexion habituel.
    /// </summary>
    public static Point2D GetOrthogonalAttachment(DiagramNode node, Point2D waypoint)
    {
        ArgumentNullException.ThrowIfNull(node);
        var withinX = waypoint.X >= node.X && waypoint.X <= node.X + node.Width;
        var withinY = waypoint.Y >= node.Y && waypoint.Y <= node.Y + node.Height;
        if (withinX && !withinY)
            return new Point2D(waypoint.X, waypoint.Y < node.Y ? node.Y : node.Y + node.Height);
        if (withinY && !withinX)
            return new Point2D(waypoint.X < node.X ? node.X : node.X + node.Width, waypoint.Y);
        return GetConnectionPoint(node, waypoint);
    }
}
