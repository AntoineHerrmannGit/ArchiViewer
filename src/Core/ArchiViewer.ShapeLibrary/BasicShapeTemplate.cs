using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.ShapeLibrary;

/// <summary>
/// Modèle qui crée une forme d’un type donné (rectangle, ellipse, note…), avec les valeurs par défaut de ce type
/// (<see cref="DiagramNodeFactory"/>) et le nom du modèle pour titre.
/// </summary>
/// <param name="Shape">Type de la forme créée ; jamais <see cref="DiagramShapeKind.Icon"/>.</param>
public sealed record BasicShapeTemplate(
    string Id,
    string Name,
    DiagramShapeKind Shape,
    string IconData,
    ColorEnum Color,
    string Keywords = "") : ShapeTemplate(Id, Name, IconData, Color, Keywords)
{
    public override DiagramNode CreateNode() => DiagramNodeFactory.Create(Shape, Name);
}
