using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Paths;

/// <summary>Calculs sur les courbes de Bézier.</summary>
public static class BezierMath
{
    /// <summary>Point et tangente unitaire d’une Bézier cubique au paramètre <paramref name="progress"/>.</summary>
    public static (Point2D Position, Vector2D Tangent) GetCubicPointAndTangent(
        Point2D start, Point2D control1, Point2D control2, Point2D end, double progress)
    {
        var inverse = 1 - progress;
        var position = new Point2D(
            inverse * inverse * inverse * start.X +
            3 * inverse * inverse * progress * control1.X +
            3 * inverse * progress * progress * control2.X +
            progress * progress * progress * end.X,
            inverse * inverse * inverse * start.Y +
            3 * inverse * inverse * progress * control1.Y +
            3 * inverse * progress * progress * control2.Y +
            progress * progress * progress * end.Y);
        var tangent = new Vector2D(
            3 * inverse * inverse * (control1.X - start.X) +
            6 * inverse * progress * (control2.X - control1.X) +
            3 * progress * progress * (end.X - control2.X),
            3 * inverse * inverse * (control1.Y - start.Y) +
            6 * inverse * progress * (control2.Y - control1.Y) +
            3 * progress * progress * (end.Y - control2.Y));
        if (tangent.LengthSquared < 0.001)
            tangent = end - start;
        if (tangent.LengthSquared < 0.001)
            tangent = Vector2D.UnitX;
        return (position, tangent.Normalized());
    }
}
