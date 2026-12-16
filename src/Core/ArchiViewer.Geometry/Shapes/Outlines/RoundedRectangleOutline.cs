namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Rectangle aux coins arrondis : formes Rectangle et Note.</summary>
public sealed class RoundedRectangleOutline : ShapeOutline
{
    public override OutlineDrawing Drawing => OutlineDrawing.Box;

    public override double CornerRadius => ShapeOutlines.RectangleCornerRadius;

    /// <summary>Coins arrondis (rayon de l’affichage, borné par la demi-taille), élargis de l’écart.</summary>
    public override bool Contains(double halfWidth, double halfHeight, double x, double y)
    {
        x = Math.Abs(x);
        y = Math.Abs(y);
        var radius = Math.Min(ShapeOutlines.RectangleCornerRadius, Math.Min(halfWidth, halfHeight));
        var a = halfWidth + NodeOutline.ArrowGap;
        var b = halfHeight + NodeOutline.ArrowGap;
        if (x > a || y > b)
            return false;

        // Dans un coin : distance au centre de l’arrondi.
        var cornerX = halfWidth - radius;
        var cornerY = halfHeight - radius;
        if (x <= cornerX || y <= cornerY)
            return true;
        var dx = x - cornerX;
        var dy = y - cornerY;
        var reach = radius + NodeOutline.ArrowGap;
        return dx * dx + dy * dy <= reach * reach;
    }

    public override double? LineExit(double halfWidth, double halfHeight, double px, double py, double dx, double dy)
    {
        var gap = NodeOutline.ArrowGap;
        var t = OutlineMath.BoxExit(px, py, dx, dy, halfWidth + gap, halfHeight + gap);
        var radius = Math.Min(ShapeOutlines.RectangleCornerRadius, Math.Min(halfWidth, halfHeight));
        var (x, y) = (px + t * dx, py + t * dy);
        var (cornerX, cornerY) = (halfWidth - radius, halfHeight - radius);
        if (Math.Abs(x) <= cornerX || Math.Abs(y) <= cornerY)
            return t;

        // Sortie par un arrondi : cercle de rayon (arrondi + écart) centré dans le coin.
        var (cx, cy) = (Math.Sign(x) * cornerX, Math.Sign(y) * cornerY);
        var (qx, qy) = (px - cx, py - cy);
        var reach = radius + gap;
        return OutlineMath.LargerRoot(dx * dx + dy * dy, 2 * (qx * dx + qy * dy), qx * qx + qy * qy - reach * reach);
    }

    public override bool SegmentEntersUnit(double ax, double ay, double bx, double by) =>
        OutlineMath.SegmentEntersUnitSquare(ax, ay, bx, by);
}
