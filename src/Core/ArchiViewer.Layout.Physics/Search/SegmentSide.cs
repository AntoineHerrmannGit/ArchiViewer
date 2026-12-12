using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics.Model;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Position d’une forme par rapport à un segment de lien : normale unitaire du segment, distance signée du centre de
/// la forme à sa droite, et demi-épaisseur de la forme le long de la normale. Sert à pousser la forme hors du segment.
/// </summary>
internal readonly record struct SegmentSide(double NormalX, double NormalY, double SignedDistance, double HalfExtent)
{
    /// <summary>Côté de la droite où se trouve le centre de la forme : 1 ou −1.</summary>
    public int Side => SignedDistance >= 0 ? 1 : -1;

    /// <summary>Mesure de la forme <paramref name="body"/> par rapport au segment (null si le segment est trop court).</summary>
    public static SegmentSide? Of(LayoutModel model, int body, Point2D from, Point2D to)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1e-6)
            return null;
        var normalX = -dy / length;
        var normalY = dx / length;
        return new SegmentSide(
            normalX,
            normalY,
            (model.CenterX[body] - from.X) * normalX + (model.CenterY[body] - from.Y) * normalY,
            Math.Abs(normalX) * model.Width[body] / 2 + Math.Abs(normalY) * model.Height[body] / 2);
    }

    /// <summary>Déplacement de <paramref name="distance"/> pixels le long de la normale, dans le sens donné (1 ou −1).</summary>
    public Point2D Shift(int direction, double distance) =>
        new(direction * NormalX * distance, direction * NormalY * distance);
}
