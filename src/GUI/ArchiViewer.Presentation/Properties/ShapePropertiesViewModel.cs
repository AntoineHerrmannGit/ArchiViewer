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
    private string _body = string.Empty;
    private bool _showBodySeparator = true;
    private bool _isNote;
    private DiagramShapeKind _shape;
    private DiagramTextAlignment _textAlignment;
    private FillingStyle _filling = FillingStyle.Solid;
    private LineStyle _borderStyle;
    private double _borderThickness = 1;
    private bool _isText;
    private bool _isIcon;
    private IReadOnlyList<Option<DiagramShapeKind>> _shapeOptions = Labels.Shapes;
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

    /// <summary>Formes proposées : l’icône s’y ajoute quand la forme a un logo.</summary>
    public IReadOnlyList<Option<DiagramShapeKind>> ShapeOptions
    {
        get => _shapeOptions;
        private set => SetProperty(ref _shapeOptions, value);
    }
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

    /// <summary>Zone de texte d’une note ; chaque frappe est enregistrée, fusionnée dans l’historique.</summary>
    public string Body
    {
        get => _body;
        set => Edit(ref _body, value ?? string.Empty, body =>
        {
            _diagram.Editor.SetNodeBody(_nodeId, body, coalesceTextInput: true);
            _diagram.AfterEdit(textInput: true);
        });
    }

    /// <summary>Note : trait entre le titre et la zone de texte.</summary>
    public bool ShowBodySeparator
    {
        get => _showBodySeparator;
        set => Edit(ref _showBodySeparator, value, visible => Apply(() => _diagram.Editor.SetBodySeparator([_nodeId], visible)));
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
            {
                OnPropertyChanged(nameof(IsNotText));
                OnPropertyChanged(nameof(HasBox));
                OnPropertyChanged(nameof(ShowsTextAlignment));
            }
        }
    }

    public bool IsNotText => !IsText;

    /// <summary>Icône : fond, contour et image masqués ; la couleur du contour devient celle du logo.</summary>
    public bool IsIcon
    {
        get => _isIcon;
        private set
        {
            if (SetProperty(ref _isIcon, value))
                OnPropertyChanged(nameof(HasBox));
        }
    }

    /// <summary>Vrai pour les formes dessinées dans un cadre (ni texte ni icône) : fond, contour, image.</summary>
    public bool HasBox => !IsText && !IsIcon;

    /// <summary>Note : zone de texte et séparation proposées.</summary>
    public bool IsNote
    {
        get => _isNote;
        private set
        {
            if (SetProperty(ref _isNote, value))
                OnPropertyChanged(nameof(ShowsTextAlignment));
        }
    }

    /// <summary>L’alignement s’applique au texte d’une forme « Texte » et à celui d’une note.</summary>
    public bool ShowsTextAlignment => IsText || IsNote;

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
            Body = string.Empty;
            ImageHint = selection.NodeIds.Count > 1 ? "Sélection multiple" : "Aucune forme sélectionnée";
            FillColor.SetSelection(null);
            BorderColor.SetSelection(null);
            TextColor.SetSelection(null);
            return;
        }

        _nodeId = node.Id;
        ShapeOptions = node.HasIcon ? Labels.ShapesWithIcon : Labels.Shapes;
        Title = node.Title;
        Body = node.Body;
        ShowBodySeparator = node.ShowBodySeparator;
        Shape = node.Shape;
        TextAlignment = node.TextAlignment;
        Filling = node.Filling;
        BorderStyle = node.BorderStyle;
        BorderThickness = node.BorderThickness;
        IsText = node.IsText;
        IsNote = node.IsNote;
        IsIcon = node.IsIcon;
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
