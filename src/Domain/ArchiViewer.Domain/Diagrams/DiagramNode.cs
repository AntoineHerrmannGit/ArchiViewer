using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Domain.Diagrams;

/// <summary>Forme du diagramme. L’ordre des propriétés fixe l’ordre du JSON.</summary>
public sealed class DiagramNode
{
    /// <summary>Hauteur par défaut d’une forme qui n’est pas un texte.</summary>
    public const double DefaultHeight = 100;

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "Nouvelle forme";

    /// <summary>
    /// Zone de texte d’une note, sous le titre. Conservée si la forme change (elle réapparaît si la forme
    /// redevient une note), mais affichée seulement pour une note.
    /// </summary>
    public string Body { get; set; } = string.Empty;

    public DiagramShapeKind Shape { get; set; } = DiagramShapeKind.Rectangle;
    public double X { get; set; } = 120;
    public double Y { get; set; } = 120;
    public double Width { get; set; } = 180;
    public double Height { get; set; } = DefaultHeight;
    public DiagramTextAlignment TextAlignment { get; set; } = DiagramTextAlignment.Left;

    /// <summary>Note : un trait de la couleur du contour sépare le titre de la zone de texte.</summary>
    public bool ShowBodySeparator { get; set; } = true;

    public ColorEnum FillColor { get; set; } = ColorEnum.Transparent;
    public ColorEnum? TextColor { get; set; }
    public ColorEnum BorderColor { get; set; } = ColorEnum.Blue;
    public LineStyle BorderStyle { get; set; } = LineStyle.Solid;
    public int BorderThickness { get; set; } = 2;
    public FillingStyle Filling { get; set; } = FillingStyle.Solid;
    public int LayerOrder { get; set; }
    public Guid? GroupId { get; set; }

    /// <summary>Image intégrée. Le tableau n’est jamais modifié en place : on le remplace.</summary>
    public byte[]? ImageData { get; set; }

    public bool IsText => Shape == DiagramShapeKind.Text;

    public bool IsNote => Shape == DiagramShapeKind.Note;

    public bool HasImage => ImageData is { Length: > 0 };

    /// <summary>Copie de la forme ; les données d’image sont partagées.</summary>
    public DiagramNode Clone() => (DiagramNode)MemberwiseClone();
}
