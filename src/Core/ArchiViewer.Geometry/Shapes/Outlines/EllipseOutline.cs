namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Ellipse inscrite dans la forme.</summary>
public sealed class EllipseOutline : ShapeOutline
{
    public override OutlineDrawing Drawing => OutlineDrawing.Ellipse;

    public override bool Contains(double halfWidth, double halfHeight, double x, double y)
    {
        var a = halfWidth + NodeOutline.ArrowGap;
        var b = halfHeight + NodeOutline.ArrowGap;
        return x * x / (a * a) + y * y / (b * b) <= 1;
    }

    public override double? LineExit(double halfWidth, double halfHeight, double px, double py, double dx, double dy)
    {
        var a = halfWidth + NodeOutline.ArrowGap;
        var b = halfHeight + NodeOutline.ArrowGap;
        return OutlineMath.LargerRoot(dx * dx / (a * a) + dy * dy / (b * b), 2 * (px * dx / (a * a) + py * dy / (b * b)),
            px * px / (a * a) + py * py / (b * b) - 1);
    }

    /// <summary>Le disque unité : le segment y entre si sa distance à l’origine est inférieure à 1.</summary>
    public override bool SegmentEntersUnit(double ax, double ay, double bx, double by)
    {
        var dx = bx - ax;
        var dy = by - ay;
        var lengthSquared = dx * dx + dy * dy;
        var t = lengthSquared < 1e-12 ? 0 : Math.Clamp(-(ax * dx + ay * dy) / lengthSquared, 0, 1);
        var x = ax + t * dx;
        var y = ay + t * dy;
        return x * x + y * y < 1;
    }
}
