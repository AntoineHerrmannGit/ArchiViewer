namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>
/// Icône : logo et titre dessous, sans cadre. Les liens s’arrêtent à son rectangle ; le cadre pointillé de la
/// sélection est dessiné aux coins arrondis comme un rectangle.
/// </summary>
public sealed class IconOutline : ShapeOutline
{
    public override OutlineDrawing Drawing => OutlineDrawing.Box;

    public override double CornerRadius => ShapeOutlines.RectangleCornerRadius;

    public override bool Contains(double halfWidth, double halfHeight, double x, double y) =>
        Math.Abs(x) <= halfWidth + NodeOutline.ArrowGap && Math.Abs(y) <= halfHeight + NodeOutline.ArrowGap;

    public override double? LineExit(double halfWidth, double halfHeight, double px, double py, double dx, double dy) =>
        OutlineMath.BoxExit(px, py, dx, dy, halfWidth + NodeOutline.ArrowGap, halfHeight + NodeOutline.ArrowGap);

    public override bool SegmentEntersUnit(double ax, double ay, double bx, double by) =>
        OutlineMath.SegmentEntersUnitSquare(ax, ay, bx, by);
}
