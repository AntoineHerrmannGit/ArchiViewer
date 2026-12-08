using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ArchiViewer.Domain.Diagrams;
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
/// Dessin d’une forme : fond, image, contour et titre (ou zone d’édition du titre).
/// Les éléments sont recréés seulement quand la nature de la forme change ; sinon ils sont mis à jour.
/// </summary>
public sealed class NodeElement : Grid
{
    public const double TitleFontSize = 14;

    private NodeViewModel? _node;
    private (DiagramShapeKind Shape, bool HasImage, double Width, double Height)? _structure;
    private FrameworkElement? _shape;
    private System.Windows.Controls.Image? _image;
    private ShapeElement? _outline;
    private readonly Border _titleSurface = new() { IsHitTestVisible = false };
    private readonly TextBlock _title = new() { FontSize = TitleFontSize, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, IsHitTestVisible = false };
    private TextBox? _editor;

    public NodeElement()
    {
        _titleSurface.Child = _title;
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
        UpdateOutline();
        UpdateTitle(node);
        UpdateEditor(node);
    }

    private void BuildStructure(NodeViewModel node)
    {
        Children.Clear();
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
        Children.Add(_shape);

        _image = null;
        if (!node.IsText && node.ImageData is { } data)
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
            Children.Add(_image);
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
        Children.Add(_outline);
        Children.Add(_titleSurface);
    }

    private void UpdateFill(NodeViewModel node)
    {
        var fill = node.IsText ? Brushes.Transparent : DiagramBrushes.Fill(node.FillColor, node.Filling);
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

        _outline.Stroke = node.IsText ? Brushes.Transparent : DiagramBrushes.Line(node.BorderColor, node.BorderStyle);
        _outline.StrokeThickness = node.DisplayBorderThickness;
        _outline.StrokeDashArray = DiagramBrushes.DashArray(node.BorderStyle);
    }

    private void UpdateTitle(NodeViewModel node)
    {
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

        var isText = node.IsText;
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
        _editor.VerticalContentAlignment = isText ? VerticalAlignment.Top : VerticalAlignment.Center;
        _editor.Width = isText ? Math.Max(1, node.Width - 8) : double.NaN;
        _editor.MaxWidth = Math.Max(1, node.Width - (isText ? 8 : 48));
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
