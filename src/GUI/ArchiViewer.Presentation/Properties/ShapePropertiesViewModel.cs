using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Properties;

/// <summary>Propriétés d’une forme seule.</summary>
public sealed class ShapePropertiesViewModel : PanelViewModel
{
    private readonly DiagramViewModel _diagram;
    private Guid _nodeId;
    private string _title = string.Empty;
    private DiagramShapeKind _shape;
    private DiagramTextAlignment _textAlignment;
    private FillingStyle _filling = FillingStyle.Solid;
    private LineStyle _borderStyle;
    private double _borderThickness = 1;
    private bool _isText;
    private bool _hasImage;
    private string _imageHint = "Aucune image";

    public ShapePropertiesViewModel(DiagramViewModel diagram)
    {
        _diagram = diagram;
        FillColor = new ColorPaletteViewModel(false, color => ApplyColor(color, node => node.FillColor, _diagram.Editor.SetFillColor));
        BorderColor = new ColorPaletteViewModel(false, color => ApplyColor(color, node => node.BorderColor, _diagram.Editor.SetBorderColor));
        TextColor = new ColorPaletteViewModel(true, ApplyTextColor);
        ChooseImageCommand = new RelayCommand(ChooseImage);
        RemoveImageCommand = new RelayCommand(RemoveImage);
    }

    public IReadOnlyList<Option<DiagramShapeKind>> ShapeOptions => Labels.Shapes;
    public IReadOnlyList<Option<DiagramTextAlignment>> TextAlignmentOptions => Labels.TextAlignments;
    public IReadOnlyList<Option<FillingStyle>> FillingOptions => Labels.Fillings;
    public IReadOnlyList<Option<LineStyle>> BorderStyleOptions => Labels.LineStyles;

    public ColorPaletteViewModel FillColor { get; }
    public ColorPaletteViewModel BorderColor { get; }
    public ColorPaletteViewModel TextColor { get; }

    public RelayCommand ChooseImageCommand { get; }
    public RelayCommand RemoveImageCommand { get; }

    /// <summary>Titre ; chaque frappe est enregistrée, fusionnée dans l’historique.</summary>
    public string Title
    {
        get => _title;
        set => Edit(ref _title, value ?? string.Empty, title =>
        {
            _diagram.Editor.SetNodeTitle(_nodeId, title, coalesceTextInput: true);
            _diagram.AfterEdit(textInput: true);
        });
    }

    public DiagramShapeKind Shape
    {
        get => _shape;
        set => Edit(ref _shape, value, shape => Apply(() => _diagram.Editor.SetShape([_nodeId], shape)));
    }

    public DiagramTextAlignment TextAlignment
    {
        get => _textAlignment;
        set => Edit(ref _textAlignment, value, alignment => Apply(() => _diagram.Editor.SetTextAlignment([_nodeId], alignment)));
    }

    public FillingStyle Filling
    {
        get => _filling;
        set => Edit(ref _filling, value, filling => Apply(() => _diagram.Editor.SetFilling([_nodeId], filling)));
    }

    public LineStyle BorderStyle
    {
        get => _borderStyle;
        set => Edit(ref _borderStyle, value, style => Apply(() => _diagram.Editor.SetBorderStyle([_nodeId], style)));
    }

    /// <summary>Épaisseur du contour (curseur de 1 à 8, valeurs entières).</summary>
    public double BorderThickness
    {
        get => _borderThickness;
        set => Edit(ref _borderThickness, value, thickness =>
            Apply(() => _diagram.Editor.SetBorderThickness([_nodeId], (int)Math.Round(thickness))));
    }

    /// <summary>Forme « Texte » : alignement proposé, apparence et image masquées.</summary>
    public bool IsText
    {
        get => _isText;
        private set
        {
            if (SetProperty(ref _isText, value))
                OnPropertyChanged(nameof(IsNotText));
        }
    }

    public bool IsNotText => !IsText;

    public bool HasImage
    {
        get => _hasImage;
        private set => SetProperty(ref _hasImage, value);
    }

    public string ImageHint
    {
        get => _imageHint;
        private set => SetProperty(ref _imageHint, value);
    }

    protected override void OnRefresh()
    {
        var node = _diagram.GetSingleSelectedNode();
        var selection = _diagram.Selection;
        IsVisible = node is not null && _diagram.GetSelectedGroup().Count == 0 && selection.EdgeId is null;
        if (node is null)
        {
            Title = string.Empty;
            ImageHint = selection.NodeIds.Count > 1 ? "Sélection multiple" : "Aucune forme sélectionnée";
            FillColor.SetSelection(null);
            BorderColor.SetSelection(null);
            TextColor.SetSelection(null);
            return;
        }

        _nodeId = node.Id;
        Title = node.Title;
        Shape = node.Shape;
        TextAlignment = node.TextAlignment;
        Filling = node.Filling;
        BorderStyle = node.BorderStyle;
        BorderThickness = node.BorderThickness;
        IsText = node.IsText;
        HasImage = node.HasImage;
        ImageHint = _diagram.EmbeddedImageFileName is { } fileName && node.HasImage
            ? $"{fileName} (intégrée)"
            : node.HasImage ? "Image intégrée au fichier" : "Aucune image";
        FillColor.SetSelection(node.FillColor);
        BorderColor.SetSelection(node.BorderColor);
        TextColor.SetSelection(node.TextColor, themeColorSelected: node.TextColor is null);
    }

    private void Apply(Action change)
    {
        change();
        _diagram.AfterEdit();
    }

    private void ApplyColor(ColorEnum? color, Func<DiagramNode, ColorEnum> current, Action<IEnumerable<Guid>, ColorEnum> apply)
    {
        if (color is not { } value || _diagram.GetSingleSelectedNode() is not { } node)
            return;

        if (current(node) != value)
            Apply(() => apply([node.Id], value));
        Refresh();
    }

    private void ApplyTextColor(ColorEnum? color)
    {
        if (_diagram.GetSingleSelectedNode() is not { } node)
            return;

        if (node.TextColor != color)
            Apply(() => _diagram.Editor.SetTextColor([node.Id], color));
        Refresh();
    }

    private void ChooseImage()
    {
        _diagram.ChooseImage();
        Refresh();
    }

    private void RemoveImage()
    {
        if (_diagram.GetSingleSelectedNode() is not { } node)
            return;

        Apply(() => _diagram.Editor.SetImage(node.Id, null));
        Refresh();
    }
}
