using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Geometry.Shapes.Outlines;

/// <summary>
/// Contour d’un type de forme : tout ce que la géométrie et le rendu ont besoin de savoir sur lui. Une seule classe
/// par type de forme (<see cref="ShapeOutlines.For"/>) : ajouter un type de forme, c’est ajouter une classe.
/// <para>
/// Les calculs se font dans le repère de la forme : origine au centre, demi-largeur et demi-hauteur données. Deux
/// tailles de contour servent : le contour dessiné élargi de l’écart laissé avant la pointe des liens
/// (<see cref="NodeOutline.ArrowGap"/>), et la forme « pleine » ramenée au carré [-1, 1]² pour les défauts des liens.
/// </para>
/// </summary>
public abstract class ShapeOutline
{
    /// <summary>Manière de dessiner ce contour dans l’interface.</summary>
    public abstract OutlineDrawing Drawing { get; }

    /// <summary>Rayon des coins dessinés, pour <see cref="OutlineDrawing.Box"/>.</summary>
    public virtual double CornerRadius => 0;

    /// <summary>
    /// Contour dessiné, en coordonnées locales (0,0 en haut à gauche), pour <see cref="OutlineDrawing.Path"/> ;
    /// null pour les autres dessins.
    /// </summary>
    public virtual PathFigure2D? CreateFigure(double width, double height) => null;

    /// <summary>
    /// Traits intérieurs dessinés avec le contour mais qui n’en font pas partie (le bord du couvercle d’un cylindre),
    /// en coordonnées locales, pour <see cref="OutlineDrawing.Path"/>.
    /// </summary>
    public virtual IReadOnlyList<PathFigure2D> CreateDetails(double width, double height) => [];

    /// <summary>
    /// Vrai si le point (<paramref name="x"/>, <paramref name="y"/>), relatif au centre, est dans le contour dessiné
    /// élargi de <see cref="NodeOutline.ArrowGap"/>.
    /// </summary>
    public abstract bool Contains(double halfWidth, double halfHeight, double x, double y);

    /// <summary>
    /// Paramètre t, non borné, où la droite (<paramref name="px"/>, <paramref name="py"/>) + t ·
    /// (<paramref name="dx"/>, <paramref name="dy"/>), partie de l’intérieur, sort du contour élargi ; null si le calcul
    /// exact n’est pas connu (l’appelant cherche alors par dichotomie avec <see cref="Contains"/>).
    /// </summary>
    public abstract double? LineExit(double halfWidth, double halfHeight, double px, double py, double dx, double dy);

    /// <summary>
    /// Vrai si le segment, exprimé dans le repère où la forme pleine remplit le carré [-1, 1]², entre à l’intérieur
    /// de la forme.
    /// </summary>
    public abstract bool SegmentEntersUnit(double ax, double ay, double bx, double by);

    /// <summary>
    /// Agrandissement horizontal et vertical du rectangle de la forme qui repousse son contour de
    /// <paramref name="clearance"/> : la marge elle-même, sauf pour une forme à côtés obliques.
    /// </summary>
    public virtual (double X, double Y) Growth(double halfWidth, double halfHeight, double clearance) =>
        (clearance, clearance);

    /// <summary>Agrandissement du rectangle de la forme suffisant pour trouver les liens à moins de la marge.</summary>
    public virtual double NearReach(Rect2D bounds, double clearance) => clearance;
}
