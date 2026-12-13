namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>
/// Texte libre : sans contour visible, il compte comme son rectangle entouré d’une petite marge
/// (<see cref="NodeOutline.TextMargin"/>).
/// </summary>
public sealed class TextOutline : ShapeOutline
{
    public override OutlineDrawing Drawing => OutlineDrawing.Box;

    public override bool Contains(double halfWidth, double halfHeight, double x, double y)
    {
        var margin = NodeOutline.TextMargin + NodeOutline.ArrowGap;
        return Math.Abs(x) <= halfWidth + margin && Math.Abs(y) <= halfHeight + margin;
    }

    public override double? LineExit(double halfWidth, double halfHeight, double px, double py, double dx, double dy) =>
        OutlineMath.BoxExit(px, py, dx, dy, halfWidth + NodeOutline.TextMargin + NodeOutline.ArrowGap,
            halfHeight + NodeOutline.TextMargin + NodeOutline.ArrowGap);

    public override bool SegmentEntersUnit(double ax, double ay, double bx, double by) =>
        OutlineMath.SegmentEntersUnitSquare(ax, ay, bx, by);
}
