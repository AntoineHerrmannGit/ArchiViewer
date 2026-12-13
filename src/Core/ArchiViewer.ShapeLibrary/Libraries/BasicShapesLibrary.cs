using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.ShapeLibrary.Libraries;

/// <summary>
/// Bibliothèque « Formes de base » : les types de forme géométriques et les formes de texte. Toujours la première de
/// la boîte à outils.
/// </summary>
public sealed class BasicShapesLibrary : IShapeLibrary
{
    public string Id => "formes-de-base";

    public string Name => "Formes de base";

    public int Order => 0;

    public IReadOnlyList<ShapeTemplate> Templates { get; } =
    [
        new BasicShapeTemplate("base.rectangle", "Rectangle", DiagramShapeKind.Rectangle, ShapeIcons.Rectangle, ColorEnum.Blue400, "boîte cadre carré processus"),
        new BasicShapeTemplate("base.ellipse", "Ellipse", DiagramShapeKind.Ellipse, ShapeIcons.Ellipse, ColorEnum.Blue400, "cercle ovale étape début fin"),
        new BasicShapeTemplate("base.losange", "Losange", DiagramShapeKind.Diamond, ShapeIcons.Diamond, ColorEnum.Blue400, "décision condition choix"),
        new BasicShapeTemplate("base.texte", "Texte", DiagramShapeKind.Text, ShapeIcons.Text, ColorEnum.Graphite400, "libellé titre étiquette"),
        new BasicShapeTemplate("base.note", "Note", DiagramShapeKind.Note, ShapeIcons.Note, ColorEnum.Blue400, "commentaire titre texte post-it")
    ];
}
