using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>Cylindre vertical (base de données, stockage) : silhouette, et bord du couvercle en trait intérieur.</summary>
public sealed class CylinderOutline : ProportionalOutline
{
    /// <summary>Demi-hauteur des ellipses du haut et du bas, en part de la hauteur.</summary>
    private const double Cap = 0.12;

    /// <summary>Poignée d’un quart d’ellipse en courbe de Bézier cubique.</summary>
    private const double Kappa = 0.5523;

    protected override PathFigure2D CreateRawFigure() => new(new Point2D(0, Cap),
    [
        new CubicBezierSegment2D(new Point2D(0, Cap - Kappa * Cap), new Point2D(0.5 - Kappa / 2, 0), new Point2D(0.5, 0)),
        new CubicBezierSegment2D(new Point2D(0.5 + Kappa / 2, 0), new Point2D(1, Cap - Kappa * Cap), new Point2D(1, Cap)),
        new LineSegment2D(new Point2D(1, 1 - Cap)),
        new CubicBezierSegment2D(new Point2D(1, 1 - Cap + Kappa * Cap), new Point2D(0.5 + Kappa / 2, 1), new Point2D(0.5, 1)),
        new CubicBezierSegment2D(new Point2D(0.5 - Kappa / 2, 1), new Point2D(0, 1 - Cap + Kappa * Cap), new Point2D(0, 1 - Cap))
    ], IsClosed: true);

    /// <summary>Moitié basse de l’ellipse du haut : le bord du couvercle.</summary>
    protected override IReadOnlyList<PathFigure2D> CreateRawDetails() =>
    [
        new(new Point2D(0, Cap),
        [
            new CubicBezierSegment2D(new Point2D(0, Cap + Kappa * Cap), new Point2D(0.5 - Kappa / 2, 2 * Cap), new Point2D(0.5, 2 * Cap)),
            new CubicBezierSegment2D(new Point2D(0.5 + Kappa / 2, 2 * Cap), new Point2D(1, Cap + Kappa * Cap), new Point2D(1, Cap))
        ])
    ];
}
