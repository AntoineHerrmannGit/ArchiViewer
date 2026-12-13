using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.ShapeLibrary;

/// <summary>
/// Modèle qui crée une icône : le logo (la vignette elle-même, copiée dans la forme) et le titre dessous, sans cadre.
/// </summary>
public sealed record IconTemplate(
    string Id,
    string Name,
    string IconData,
    ColorEnum Color,
    string Keywords = "") : ShapeTemplate(Id, Name, IconData, Color, Keywords)
{
    /// <summary>Largeur de l’icône créée ; sa hauteur suit le logo et le titre.</summary>
    public const double DefaultWidth = 120;

    /// <summary>Icône de la couleur du modèle, sans fond.</summary>
    public override DiagramNode CreateNode() => new()
    {
        Title = Name,
        Shape = DiagramShapeKind.Icon,
        Icon = IconData,
        Width = DefaultWidth,
        FillColor = ColorEnum.Transparent,
        BorderColor = Color,
        TextAlignment = DiagramTextAlignment.Center
    };
}
