using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Forme affichée sur le canevas.</summary>
public sealed class NodeViewModel(DiagramNode node, DiagramAppearance appearance, Action<string> titleEdited) : CanvasItemViewModel
{
    private bool _isEditingTitle;
    private bool _isEditingBody;
    private string _editingText = string.Empty;

    public DiagramNode Node { get; } = node;

    public override Guid Id => Node.Id;

    public double X => Node.X;
    public double Y => Node.Y;
    public override double Left => Node.X;
    public override double Top => Node.Y;
    public double Width => Node.Width;
    public double Height => Node.Height;
    public string Title => Node.Title;

    /// <summary>Zone de texte d’une note.</summary>
    public string Body => Node.Body;
    public bool IsNote => Node.IsNote;
    public bool ShowBodySeparator => Node.ShowBodySeparator;
    public DiagramShapeKind Shape => Node.Shape;
    public bool IsText => Node.IsText;

    /// <summary>Icône : le logo est la forme, le titre est dessous.</summary>
    public bool IsIcon => Node.IsIcon;

    /// <summary>Logo d’une icône (tracé 24 × 24).</summary>
    public string? Icon => Node.Icon;
    public DiagramTextAlignment TextAlignment => Node.TextAlignment;
    public ColorEnum FillColor => Node.FillColor;
    public FillingStyle Filling => Node.Filling;
    public ColorEnum BorderColor => Node.BorderColor;
    public LineStyle BorderStyle => Node.BorderStyle;
    public ColorEnum? TextColor => Node.TextColor;
    public byte[]? ImageData => Node.HasImage ? Node.ImageData : null;

    /// <summary>Police du titre (police du diagramme).</summary>
    public string FontFamily => appearance.DiagramFontFamily;

    /// <summary>Couleur du titre ; null pour la couleur du texte du thème.</summary>
    public string? TextColorHex => Node.TextColor?.ToHex();

    /// <summary>Épaisseur affichée du contour : renforcée quand la forme est sélectionnée (sauf texte et icône).</summary>
    public double DisplayBorderThickness =>
        IsText || IsIcon ? Node.BorderThickness
        : IsSelected ? Math.Max(3, Node.BorderThickness + 1)
        : Node.BorderThickness;

    /// <summary>
    /// Fond du titre posé sur une image : la teinte douce qui contraste le mieux avec la couleur du texte.
    /// Null sans image (fond transparent).
    /// </summary>
    public string? LabelSurfaceHex =>
        IsText || IsIcon || !Node.HasImage
            ? null
            : ColorExtensions.GetBestContrastingHex(Node.TextColor?.ToHex() ?? appearance.PrimaryTextHex);

    public bool IsEditingTitle
    {
        get => _isEditingTitle;
        internal set => SetProperty(ref _isEditingTitle, value);
    }

    /// <summary>Zone de texte d’une note en cours d’édition sur place.</summary>
    public bool IsEditingBody
    {
        get => _isEditingBody;
        internal set => SetProperty(ref _isEditingBody, value);
    }

    /// <summary>Texte en cours d’édition sur place (titre, ou zone de texte d’une note).</summary>
    public string EditingText
    {
        get => _editingText;
        set
        {
            if (SetProperty(ref _editingText, value ?? string.Empty) && (IsEditingTitle || IsEditingBody))
                titleEdited(_editingText);
        }
    }

    internal void SetEditingTextSilently(string text)
    {
        _editingText = text;
        OnPropertyChanged(nameof(EditingText));
    }

    protected override long ComputeZIndex() => (long)Node.LayerOrder * 2 + 1;

    protected override void OnSelectionChanged() => OnPropertyChanged(nameof(DisplayBorderThickness));
}
