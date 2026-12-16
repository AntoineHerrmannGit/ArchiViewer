using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes;

/// <summary>
/// Contour réel d’une forme, tel qu’il est dessiné, élargi de l’écart laissé avant la pointe des liens. Le calcul
/// propre à chaque type de forme est dans son contour (<see cref="ShapeOutlines.For"/>) ; cette classe place la forme.
/// </summary>
public static class NodeOutline
{
    /// <summary>Écart entre la pointe d’un lien et le contour de la forme.</summary>
    public const double ArrowGap = 3;

    /// <summary>Marge autour d’un texte libre, qui n’a pas de contour visible.</summary>
    public const double TextMargin = 4;

    /// <summary>Vrai si le point est dans la forme ou à moins de <see cref="ArrowGap"/> de son contour.</summary>
    public static bool Contains(DiagramNode node, Point2D point)
    {
        ArgumentNullException.ThrowIfNull(node);
        var halfWidth = node.Width / 2;
        var halfHeight = node.Height / 2;
        var x = point.X - (node.X + halfWidth);
        var y = point.Y - (node.Y + halfHeight);
        return ShapeOutlines.For(node.Shape).Contains(halfWidth, halfHeight, x, y);
    }

    /// <summary>
    /// Sortie exacte d’une droite : paramètre s ∈ [0, 1] où le segment de <paramref name="inside"/> (dans le contour
    /// élargi) à <paramref name="outside"/> (hors du contour) le traverse. Null si le contour n’a pas de calcul exact
    /// (losange, dont les arrondis se traitent par dichotomie).
    /// </summary>
    public static double? LineExit(DiagramNode node, Point2D inside, Point2D outside)
    {
        ArgumentNullException.ThrowIfNull(node);
        var halfWidth = node.Width / 2;
        var halfHeight = node.Height / 2;
        var px = inside.X - (node.X + halfWidth);
        var py = inside.Y - (node.Y + halfHeight);
        var dx = outside.X - inside.X;
        var dy = outside.Y - inside.Y;
        return ShapeOutlines.For(node.Shape).LineExit(halfWidth, halfHeight, px, py, dx, dy) is { } t ? Clamp(t) : null;
    }

    private static double Clamp(double t) => double.IsFinite(t) ? Math.Clamp(t, 0, 1) : 0;
}
