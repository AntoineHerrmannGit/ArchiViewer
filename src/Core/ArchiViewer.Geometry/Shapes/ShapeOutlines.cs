using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes.Outlines;

namespace ArchiViewer.Geometry.Shapes;

/// <summary>
/// Catalogue des contours : un <see cref="ShapeOutline"/> par type de forme. C’est le seul endroit où un type de forme
/// est associé à sa géométrie ; la mesure des défauts, la coupe des liens au contour et le rendu passent tous par lui.
/// </summary>
public static class ShapeOutlines
{
    /// <summary>Rayon des coins des rectangles.</summary>
    public const double RectangleCornerRadius = 14;

    /// <summary>Distance maximale, le long des arêtes, entre un sommet du losange et le début de son arrondi.</summary>
    public const double MaximumDiamondCornerRadius = 12;

    private static readonly RoundedRectangleOutline RoundedRectangle = new();
    private static readonly EllipseOutline Ellipse = new();
    private static readonly DiamondOutline Diamond = new();
    private static readonly TextOutline Text = new();
    private static readonly IconOutline Icon = new();
    private static readonly TriangleOutline Triangle = new();
    private static readonly HexagonOutline Hexagon = new();
    private static readonly OctagonOutline Octagon = new();
    private static readonly ParallelogramOutline Parallelogram = new();
    private static readonly CylinderOutline Cylinder = new();
    private static readonly DocumentOutline Document = new();
    private static readonly CloudOutline Cloud = new();

    /// <summary>Contour d’un type de forme.</summary>
    public static ShapeOutline For(DiagramShapeKind shape) => shape switch
    {
        DiagramShapeKind.Rectangle or DiagramShapeKind.Note => RoundedRectangle,
        DiagramShapeKind.Ellipse => Ellipse,
        DiagramShapeKind.Diamond => Diamond,
        DiagramShapeKind.Text => Text,
        DiagramShapeKind.Icon => Icon,
        DiagramShapeKind.Triangle => Triangle,
        DiagramShapeKind.Hexagon => Hexagon,
        DiagramShapeKind.Octagon => Octagon,
        DiagramShapeKind.Parallelogram => Parallelogram,
        DiagramShapeKind.Cylinder => Cylinder,
        DiagramShapeKind.Document => Document,
        DiagramShapeKind.Cloud => Cloud,
        _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, "Type de forme sans contour.")
    };

    /// <summary>Losange aux coins arrondis de la taille donnée.</summary>
    public static PathFigure2D CreateDiamond(double width, double height) => Diamond.CreateFigure(width, height);
}
