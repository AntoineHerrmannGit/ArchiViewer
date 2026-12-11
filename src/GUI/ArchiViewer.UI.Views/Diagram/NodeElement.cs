using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Editing.Text;
using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.UI.Controls.Rendering;
using ArchiViewer.UI.Controls.Themes;
using ArchiViewer.UI.Views.Rendering;
using ShapeElement = System.Windows.Shapes.Shape;
using WpfEllipse = System.Windows.Shapes.Ellipse;
using WpfPath = System.Windows.Shapes.Path;
using WpfRectangle = System.Windows.Shapes.Rectangle;

namespace ArchiViewer.UI.Views.Diagram;

/// <summary>
/// Dessin d’une forme : fond, image, contour et titre (ou zone d’édition du titre). Une note dispose en plus,
/// sous le titre, d’un trait de séparation facultatif et de sa zone de texte (éditable sur place), selon
/// <see cref="NoteLayout"/>, la mise en page qui sert aussi à calculer sa hauteur. Une icône n’a ni fond ni contour :
/// son logo vectoriel, puis son titre, selon <see cref="IconLayout"/> ; un cadre pointillé la signale sélectionnée.
/// Les éléments sont recréés seulement quand la nature de la forme change ; sinon ils sont mis à jour.
/// </summary>
public sealed class NodeElement : Grid
{
    public const double TitleFontSize = 14;

    /// <summary>Épaisseur du cadre pointillé d’une icône sélectionnée.</summary>
    private const double SelectedIconFrameThickness = 1.5;

    private NodeViewModel? _node;
    private (DiagramShapeKind Shape, bool HasImage, double Width, double Height)? _structure;
    private FrameworkElement? _shape;
    private System.Windows.Controls.Image? _image;
    private ShapeElement? _outline;
    private WpfPath? _logo;
    private readonly Border _titleSurface = new() { IsHitTestVisible = false };
    private readonly TextBlock _title = new() { FontSize = TitleFontSize, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, IsHitTestVisible = false };
    private TextBox? _editor;
    private readonly Border _separator = new() { Height = NoteLayout.SeparatorThickness, IsHitTestVisible = false };
    private readonly Border _bodySurface = new() { IsHitTestVisible = false };
    private readonly TextBlock _body = new() { FontSize = NoteLayout.BodyFontSize, TextWrapping = TextWrapping.Wrap, IsHitTestVisible = false };
    private TextBox? _bodyEditor;
    private readonly Grid _noteContent = new() { Margin = new Thickness(NoteLayout.Padding) };

    public NodeElement()
    {
        _titleSurface.Child = _title;
        _bodySurface.Child = _body;
        _separator.Margin = new Thickness(0, (NoteLayout.SeparatorSpacing - NoteLayout.SeparatorThickness) / 2, 0,
            (NoteLayout.SeparatorSpacing - NoteLayout.SeparatorThickness) / 2);

        // Note : titre (ajouté par BuildStructure), séparation (hauteur fixe, trait facultatif au milieu), zone de texte.
        _noteContent.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _noteContent.RowDefinitions.Add(new RowDefinition { Height = new GridLength(NoteLayout.SeparatorSpacing) });
        _noteContent.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        SetRow(_separator, 1);
        SetRow(_bodySurface, 2);
        _noteContent.Children.Add(_separator);
        _noteContent.Children.Add(_bodySurface);
        SetBinding(CursorProperty, new Binding { Path = new PropertyPath(DiagramView.NodeCursorProperty), RelativeSource = RelativeSource.Self });
        DataContextChanged += OnDataContextChanged;
    }

    public NodeViewModel? Node => _node;

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_node is not null)
            _node.PropertyChanged -= OnNodePropertyChanged;
        _node = e.NewValue as NodeViewModel;
        _structure = null;
        if (_node is null)
            return;

        _node.PropertyChanged += OnNodePropertyChanged;
        Update();
    }

    private void OnNodePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NodeViewModel.EditingText) || e.PropertyName == nameof(NodeViewModel.ZIndex))
            return;
        if (e.PropertyName == nameof(NodeViewModel.IsSelected) || e.PropertyName == nameof(NodeViewModel.DisplayBorderThickness))
        {
            UpdateOutline();
            return;
        }
        Update();
    }

    private void Update()
    {
        if (_node is not { } node)
            return;

        Width = node.Width;
        Height = node.Height;
        var structure = (node.Shape, node.ImageData is not null, node.Width, node.Height);
        if (_structure != structure)
        {
            _structure = structure;
            BuildStructure(node);
        }

        UpdateFill(node);
        UpdateLogo(node);
        UpdateOutline();
        UpdateTitle(node);
        UpdateEditor(node);
        UpdateBody(node);
        UpdateBodyEditor(node);
    }

    private void BuildStructure(NodeViewModel node)
    {
        // Le calque du texte reste dans l’arbre visuel : le retirer ferait perdre le focus à une édition sur place,
        // or la hauteur d’un texte ou d’une note (donc la structure) change pendant la saisie.
        var textLayer = node.IsNote ? (UIElement)_noteContent : _titleSurface;
        for (var index = Children.Count - 1; index >= 0; index--)
        {
            if (!ReferenceEquals(Children[index], textLayer))
                Children.RemoveAt(index);
        }

        var titleParent = node.IsNote ? (Panel)_noteContent : this;
        if (!ReferenceEquals(_titleSurface.Parent, titleParent))
        {
            (_titleSurface.Parent as Panel)?.Children.Remove(_titleSurface);
            if (node.IsNote)
                _noteContent.Children.Insert(0, _titleSurface);
        }
        if (!Children.Contains(textLayer))
            Children.Add(textLayer);

        var layer = 0;
        var width = node.Width;
        var height = node.Height;
        _shape = node.Shape switch
        {
            DiagramShapeKind.Ellipse => new WpfEllipse(),
            DiagramShapeKind.Diamond => new WpfPath { Data = WpfGeometry.CreateDiamond(width, height), Stretch = Stretch.Fill },
            DiagramShapeKind.Text => new Border { Background = Brushes.Transparent },
            _ => new Border { CornerRadius = new CornerRadius(ShapeOutlines.RectangleCornerRadius) }
        };
        _shape.Width = width;
        _shape.Height = height;
        Children.Insert(layer++, _shape);

        _logo = null;
        if (node.IsIcon)
        {
            _logo = new WpfPath
            {
                Stretch = Stretch.None,
                VerticalAlignment = VerticalAlignment.Top,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                IsHitTestVisible = false
            };
            Children.Insert(layer++, _logo);
        }

        _image = null;
        if (!node.IsText && !node.IsIcon && node.ImageData is { } data)
        {
            _image = new System.Windows.Controls.Image
            {
                Source = ImageCache.Get(data),
                Stretch = Stretch.UniformToFill,
                IsHitTestVisible = false,
                Clip = node.Shape switch
                {
                    DiagramShapeKind.Ellipse => new EllipseGeometry(new Rect(0, 0, width, height)),
                    DiagramShapeKind.Diamond => WpfGeometry.CreateDiamond(width, height),
                    _ => new RectangleGeometry(new Rect(0, 0, width, height), ShapeOutlines.RectangleCornerRadius, ShapeOutlines.RectangleCornerRadius)
                }
            };
            Children.Insert(layer++, _image);
        }

        _outline = node.Shape switch
        {
            DiagramShapeKind.Ellipse => new WpfEllipse { Fill = Brushes.Transparent },
            DiagramShapeKind.Diamond => new WpfPath
            {
                Data = WpfGeometry.CreateDiamond(width, height),
                Fill = Brushes.Transparent,
                Stretch = Stretch.Fill,
                IsHitTestVisible = false
            },
            DiagramShapeKind.Text => new WpfRectangle { Fill = Brushes.Transparent, IsHitTestVisible = false },
            _ => new WpfRectangle
            {
                RadiusX = ShapeOutlines.RectangleCornerRadius,
                RadiusY = ShapeOutlines.RectangleCornerRadius,
                Fill = Brushes.Transparent,
                IsHitTestVisible = false
            }
        };
        _outline.StrokeDashCap = PenLineCap.Round;
        Children.Insert(layer, _outline);
    }

    private void UpdateFill(NodeViewModel node)
    {
        var fill = node.IsText || node.IsIcon ? Brushes.Transparent : DiagramBrushes.Fill(node.FillColor, node.Filling);
        switch (_shape)
        {
            case Border border:
                border.Background = fill;
                break;
            case ShapeElement shape:
                shape.Fill = fill;
                break;
        }
    }

    private void UpdateOutline()
    {
        if (_node is not { } node || _outline is null)
            return;

        if (node.IsIcon)
        {
            _outline.Stroke = node.IsSelected ? DiagramBrushes.Solid(node.BorderColor) : Brushes.Transparent;
            _outline.StrokeThickness = SelectedIconFrameThickness;
            _outline.StrokeDashArray = DiagramBrushes.DashArray(LineStyle.Dashed);
            return;
        }

        _outline.Stroke = node.IsText ? Brushes.Transparent : DiagramBrushes.Line(node.BorderColor, node.BorderStyle);
        _outline.StrokeThickness = node.DisplayBorderThickness;
        _outline.StrokeDashArray = DiagramBrushes.DashArray(node.BorderStyle);
    }

    /// <summary>Logo d’une icône : tracé 24 × 24 agrandi au côté du logo, trait proportionnel, couleur du contour.</summary>
    private void UpdateLogo(NodeViewModel node)
    {
        if (_logo is null)
            return;

        var size = IconLayout.LogoSize(node.Width);
        var scale = size / IconPath.BoxSize;
        _logo.Data = TryParseIcon(node.Icon);
        _logo.RenderTransform = new ScaleTransform(scale, scale);
        _logo.Width = IconPath.BoxSize;
        _logo.Height = IconPath.BoxSize;
        _logo.HorizontalAlignment = HorizontalAlignment.Left;
        _logo.Margin = new Thickness((node.Width - size) / 2, IconLayout.Padding, 0, 0);
        _logo.Stroke = DiagramBrushes.Solid(node.BorderColor);
        _logo.StrokeThickness = IconLayout.StrokeThickness;
    }

    private static System.Windows.Media.Geometry? TryParseIcon(string? icon)
    {
        if (string.IsNullOrEmpty(icon))
            return null;
        try
        {
            return IconGeometry.Parse(icon);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private void UpdateTitle(NodeViewModel node)
    {
        if (node.IsNote)
        {
            UpdateNoteTitle(node);
            return;
        }

        if (node.IsIcon)
        {
            UpdateIconTitle(node);
            return;
        }

        var isText = node.IsText;
        _title.Text = node.Title;
        _title.FontFamily = new FontFamily(node.FontFamily);
        ApplyTextBrush(_title, TextBlock.ForegroundProperty, node);
        _title.TextAlignment = isText ? ToTextAlignment(node.TextAlignment) : TextAlignment.Center;
        _title.VerticalAlignment = isText ? VerticalAlignment.Top : VerticalAlignment.Center;
        _title.HorizontalAlignment = isText ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        _title.Width = isText ? Math.Max(1, node.Width - 8) : double.NaN;
        _title.MaxWidth = Math.Max(1, node.Width - (isText ? 8 : 48));

        _titleSurface.Background = node.LabelSurfaceHex is { } surface ? DiagramBrushes.Solid(surface) : Brushes.Transparent;
        _titleSurface.CornerRadius = isText ? new CornerRadius(0) : new CornerRadius(6);
        _titleSurface.Padding = isText ? new Thickness(0) : new Thickness(6, 3, 6, 3);
        _titleSurface.Width = isText ? Math.Max(1, node.Width - 8) : double.NaN;
        _titleSurface.HorizontalAlignment = isText ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        _titleSurface.VerticalAlignment = isText ? VerticalAlignment.Top : VerticalAlignment.Center;
        _titleSurface.Margin = isText ? new Thickness(4) : new Thickness(12);
    }

    /// <summary>Titre d’une icône : sous le logo, centré, sur toute la largeur de la forme.</summary>
    private void UpdateIconTitle(NodeViewModel node)
    {
        _title.Text = node.Title;
        _title.FontFamily = new FontFamily(node.FontFamily);
        ApplyTextBrush(_title, TextBlock.ForegroundProperty, node);
        _title.TextAlignment = TextAlignment.Center;
        _title.VerticalAlignment = VerticalAlignment.Top;
        _title.HorizontalAlignment = HorizontalAlignment.Stretch;
        _title.Width = double.NaN;
        _title.MaxWidth = Math.Max(1, node.Width);

        _titleSurface.Background = Brushes.Transparent;
        _titleSurface.CornerRadius = new CornerRadius(0);
        _titleSurface.Padding = new Thickness(0);
        _titleSurface.Width = Math.Max(1, node.Width);
        _titleSurface.HorizontalAlignment = HorizontalAlignment.Left;
        _titleSurface.VerticalAlignment = VerticalAlignment.Top;
        _titleSurface.Margin = new Thickness(0, IconLayout.TitleTop(node.Width), 0, 0);
    }

    /// <summary>Titre d’une note : en haut, sur toute la largeur utile, aligné comme le texte.</summary>
    private void UpdateNoteTitle(NodeViewModel node)
    {
        _title.Text = node.Title;
        _title.FontFamily = new FontFamily(node.FontFamily);
        ApplyTextBrush(_title, TextBlock.ForegroundProperty, node);
        _title.TextAlignment = ToTextAlignment(node.TextAlignment);
        _title.VerticalAlignment = VerticalAlignment.Top;
        _title.HorizontalAlignment = HorizontalAlignment.Stretch;
        _title.Width = double.NaN;
        _title.MaxWidth = NoteLayout.ContentWidth(node.Width);

        _titleSurface.Background = node.LabelSurfaceHex is { } surface ? DiagramBrushes.Solid(surface) : Brushes.Transparent;
        _titleSurface.CornerRadius = new CornerRadius(0);
        _titleSurface.Padding = new Thickness(0);
        _titleSurface.Width = double.NaN;
        _titleSurface.HorizontalAlignment = HorizontalAlignment.Stretch;
        _titleSurface.VerticalAlignment = VerticalAlignment.Top;
        _titleSurface.Margin = new Thickness(0);
    }

    /// <summary>Séparation et zone de texte d’une note.</summary>
    private void UpdateBody(NodeViewModel node)
    {
        if (!node.IsNote)
            return;

        _separator.Background = node.ShowBodySeparator ? DiagramBrushes.Line(node.BorderColor, node.BorderStyle) : Brushes.Transparent;
        _body.Text = node.Body;
        _body.FontFamily = new FontFamily(node.FontFamily);
        ApplyTextBrush(_body, TextBlock.ForegroundProperty, node);
        _body.TextAlignment = ToTextAlignment(node.TextAlignment);
        _bodySurface.Background = node.LabelSurfaceHex is { } surface ? DiagramBrushes.Solid(surface) : Brushes.Transparent;
        _bodySurface.VerticalAlignment = VerticalAlignment.Top;
    }

    /// <summary>Édition sur place de la zone de texte d’une note : Entrée ajoute une ligne, Ctrl+Entrée valide, Échap annule.</summary>
    private void UpdateBodyEditor(NodeViewModel node)
    {
        if (!node.IsEditingBody)
        {
            if (_bodyEditor is null)
                return;

            _bodyEditor.LostKeyboardFocus -= OnEditorLostFocus;
            _bodyEditor = null;
            _bodySurface.Child = _body;
            _bodySurface.IsHitTestVisible = false;
            return;
        }

        if (_bodyEditor is null)
        {
            _bodyEditor = new TextBox
            {
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                FontSize = NoteLayout.BodyFontSize,
                TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = true,
                IsUndoEnabled = true
            };
            _bodyEditor.SetBinding(TextBox.TextProperty, new Binding(nameof(NodeViewModel.EditingText))
            {
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            });
            _bodyEditor.PreviewKeyDown += OnBodyEditorKeyDown;
            _bodyEditor.LostKeyboardFocus += OnEditorLostFocus;
            _bodySurface.Child = _bodyEditor;
            _bodySurface.IsHitTestVisible = true;
            var editor = _bodyEditor;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                editor.Focus();
                editor.SelectAll();
            });
        }

        _bodyEditor.FontFamily = new FontFamily(node.FontFamily);
        ApplyTextBrush(_bodyEditor, Control.ForegroundProperty, node);
        _bodyEditor.TextAlignment = ToTextAlignment(node.TextAlignment);
    }

    private void OnBodyEditorKeyDown(object sender, KeyEventArgs e)
    {
        var validate = e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        if (!validate && e.Key != Key.Escape)
            return;

        DiagramView.GetDiagram(this)?.FinishTitleEdit(commit: validate);
        e.Handled = true;
    }

    private void UpdateEditor(NodeViewModel node)
    {
        if (!node.IsEditingTitle)
        {
            if (_editor is null)
                return;

            _editor.LostKeyboardFocus -= OnEditorLostFocus;
            _editor = null;
            _titleSurface.Child = _title;
            _titleSurface.IsHitTestVisible = false;
            return;
        }

        var isText = node.IsText || node.IsNote;
        if (_editor is null)
        {
            _editor = new TextBox
            {
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                FontSize = TitleFontSize,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                IsUndoEnabled = true
            };
            _editor.SetBinding(TextBox.TextProperty, new Binding(nameof(NodeViewModel.EditingText))
            {
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            });
            _editor.KeyDown += OnEditorKeyDown;
            _editor.LostKeyboardFocus += OnEditorLostFocus;
            _titleSurface.Child = _editor;
            _titleSurface.IsHitTestVisible = true;
            var editor = _editor;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                editor.Focus();
                editor.SelectAll();
            });
        }

        _editor.FontFamily = new FontFamily(node.FontFamily);
        ApplyTextBrush(_editor, Control.ForegroundProperty, node);
        _editor.TextAlignment = isText ? ToTextAlignment(node.TextAlignment) : TextAlignment.Center;
        _editor.VerticalContentAlignment = isText || node.IsIcon ? VerticalAlignment.Top : VerticalAlignment.Center;
        _editor.Width = node.IsText ? Math.Max(1, node.Width - 8) : node.IsIcon ? Math.Max(1, node.Width) : double.NaN;
        _editor.MaxWidth = node.IsNote ? NoteLayout.ContentWidth(node.Width)
            : node.IsIcon ? Math.Max(1, node.Width)
            : Math.Max(1, node.Width - (isText ? 8 : 48));
    }

    private void OnEditorKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Escape))
            return;

        DiagramView.GetDiagram(this)?.FinishTitleEdit(commit: e.Key == Key.Enter);
        e.Handled = true;
    }

    private void OnEditorLostFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        DiagramView.GetDiagram(this)?.FinishTitleEdit(commit: true);

    private static void ApplyTextBrush(FrameworkElement element, DependencyProperty property, NodeViewModel node)
    {
        if (node.TextColorHex is { } hex)
            element.SetValue(property, DiagramBrushes.Solid(hex));
        else
            element.SetResourceReference(property, ThemePalette.PrimaryTextBrush);
    }

    private static TextAlignment ToTextAlignment(DiagramTextAlignment alignment) => alignment switch
    {
        DiagramTextAlignment.Center => TextAlignment.Center,
        DiagramTextAlignment.Right => TextAlignment.Right,
        _ => TextAlignment.Left
    };
}
