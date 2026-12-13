using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.ShapeLibrary;

/// <summary>
/// Modèle qui crée une note préréglée : le nom du modèle pour titre, sa vignette en logo à gauche du titre, un texte
/// d’exemple et le contour (logo compris) à la couleur du modèle. Sert aux éléments de code : la zone de texte reçoit
/// les membres, comme une classe UML.
/// </summary>
/// <param name="Body">Texte de la note créée, par exemple des membres d’exemple.</param>
public sealed record NoteTemplate(
    string Id,
    string Name,
    string IconData,
    ColorEnum Color,
    string Body,
    string Keywords = "") : ShapeTemplate(Id, Name, IconData, Color, Keywords)
{
    public override DiagramNode CreateNode()
    {
        var node = DiagramNodeFactory.Create(DiagramShapeKind.Note, Name);
        node.Body = Body;
        node.Icon = IconData;
        node.BorderColor = Color;
        return node;
    }
}
