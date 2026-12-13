using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Domain.Diagrams;

/// <summary>
/// Valeurs par défaut d’une nouvelle forme, selon son type : taille, contour, texte d’une note. Seul endroit qui les
/// fixe : la boîte à outils et l’éditeur créent leurs formes par ici. La position et le plan sont posés à l’ajout.
/// </summary>
public static class DiagramNodeFactory
{
    /// <summary>Largeur d’une nouvelle note.</summary>
    public const double NoteWidth = 220;

    /// <summary>Hauteur d’un nouveau texte, avant d’être ajustée à son contenu.</summary>
    public const double TextHeight = 24;

    /// <summary>Texte d’une nouvelle note.</summary>
    public const string NoteBody = "Texte de la note";

    /// <summary>
    /// Nouvelle forme du type donné, sans position. Une icône a besoin de son logo : elle est créée par son modèle de
    /// bibliothèque, pas ici.
    /// </summary>
    public static DiagramNode Create(DiagramShapeKind shape, string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        if (shape == DiagramShapeKind.Icon)
            throw new ArgumentException("Une icône est créée par son modèle de bibliothèque.", nameof(shape));

        var isText = shape == DiagramShapeKind.Text;
        var isNote = shape == DiagramShapeKind.Note;
        return new DiagramNode
        {
            Shape = shape,
            Title = title,
            Body = isNote ? NoteBody : string.Empty,
            Width = isNote ? NoteWidth : new DiagramNode().Width,
            Height = isText ? TextHeight : DiagramNode.DefaultHeight,
            BorderStyle = isText ? LineStyle.Transparent : LineStyle.Solid,
            BorderColor = isText ? ColorEnum.Transparent : ColorEnum.Blue
        };
    }
}
