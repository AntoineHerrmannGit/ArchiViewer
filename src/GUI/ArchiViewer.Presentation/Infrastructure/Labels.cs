using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Libellés français des valeurs proposées à l’utilisateur.</summary>
public static class Labels
{
    public static IReadOnlyList<Option<DiagramShapeKind>> Shapes { get; } =
    [
        new(DiagramShapeKind.Rectangle, "Rectangle"),
        new(DiagramShapeKind.Ellipse, "Ellipse"),
        new(DiagramShapeKind.Diamond, "Losange"),
        new(DiagramShapeKind.Text, "Texte"),
        new(DiagramShapeKind.Note, "Note"),
        new(DiagramShapeKind.Triangle, "Triangle"),
        new(DiagramShapeKind.Hexagon, "Hexagone"),
        new(DiagramShapeKind.Octagon, "Octogone"),
        new(DiagramShapeKind.Parallelogram, "Parallélogramme"),
        new(DiagramShapeKind.Cylinder, "Cylindre"),
        new(DiagramShapeKind.Document, "Document"),
        new(DiagramShapeKind.Cloud, "Nuage")
    ];

    /// <summary>Formes proposées pour une forme qui a un logo : les mêmes, plus l’icône.</summary>
    public static IReadOnlyList<Option<DiagramShapeKind>> ShapesWithIcon { get; } =
        [.. Shapes, new(DiagramShapeKind.Icon, "Icône")];

    public static IReadOnlyList<Option<DiagramTextAlignment>> TextAlignments { get; } =
    [
        new(DiagramTextAlignment.Left, "Gauche"),
        new(DiagramTextAlignment.Center, "Centré"),
        new(DiagramTextAlignment.Right, "Droite")
    ];

    public static IReadOnlyList<Option<FillingStyle>> Fillings { get; } =
    [
        new(FillingStyle.Solid, "Uni"),
        new(FillingStyle.Striped, "Hachuré"),
        new(FillingStyle.Watercolor, "Aquarelle")
    ];

    public static IReadOnlyList<Option<LineStyle>> LineStyles { get; } =
    [
        new(LineStyle.Transparent, "Transparent"),
        new(LineStyle.Solid, "Continu"),
        new(LineStyle.ShortDashed, "Tirets courts"),
        new(LineStyle.Dashed, "Tirets"),
        new(LineStyle.LongDashed, "Tirets longs"),
        new(LineStyle.Dotted, "Pointillé")
    ];

    public static IReadOnlyList<Option<EdgeDirection>> Directions { get; } =
    [
        new(EdgeDirection.None, "Trait simple"),
        new(EdgeDirection.Forward, "Flèche"),
        new(EdgeDirection.Both, "Double flèche")
    ];

    /// <summary>Nature d’un diagramme.</summary>
    public static IReadOnlyList<Option<DiagramKind>> DiagramKinds { get; } =
    [
        new(DiagramKind.Drawing, "Dessin"),
        new(DiagramKind.Dependencies, "Dépendances")
    ];

    public static IReadOnlyList<Option<EdgeRouting>> Routings { get; } =
    [
        new(EdgeRouting.Straight, "Ligne droite"),
        new(EdgeRouting.Manhattan, "Manhattan"),
        new(EdgeRouting.Spline, "Courbe spline")
    ];

    /// <summary>Positions de la barre d’onglets, comme dans Visual Studio.</summary>
    public static IReadOnlyList<Option<ArchiViewer.Settings.DocumentTabPlacement>> TabPlacements { get; } =
    [
        new(ArchiViewer.Settings.DocumentTabPlacement.Top, "En haut"),
        new(ArchiViewer.Settings.DocumentTabPlacement.Left, "À gauche"),
        new(ArchiViewer.Settings.DocumentTabPlacement.Right, "À droite")
    ];

    public static IReadOnlyList<int> BorderThicknesses { get; } = [1, 2, 3, 4, 6, 8];

    public static IReadOnlyList<Option<bool>> YesNo { get; } =
    [
        new(true, "Oui"),
        new(false, "Non")
    ];

    public static string Of<T>(IReadOnlyList<Option<T>> options, T value) =>
        options.FirstOrDefault(option => EqualityComparer<T>.Default.Equals(option.Value, value))?.Label ?? value?.ToString() ?? string.Empty;

    /// <summary>Libellé d’un plan selon sa position (0 = arrière-plan).</summary>
    public static string LayerPlan(int position, int count) =>
        count == 1 ? "Plan unique"
        : position == 0 ? "Arrière-plan"
        : position == count - 1 ? "Premier plan"
        : $"Plan {position + 1}";
}
