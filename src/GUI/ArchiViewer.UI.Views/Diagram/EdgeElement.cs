using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.UI.Controls.Rendering;
using ArchiViewer.UI.Controls.Themes;
using ArchiViewer.UI.Views.Rendering;
using WpfPath = System.Windows.Shapes.Path;
using WpfPolygon = System.Windows.Shapes.Polygon;

namespace ArchiViewer.UI.Views.Diagram;

/// <summary>Dessin d’un lien : trait, flèches et libellé, en coordonnées du canevas.</summary>
public sealed class EdgeElement : Canvas
{
    public const double LabelFontSize = EdgeLabelStyle.FontSize;
    public const string LabelToolTip = "Glisser pour déplacer légèrement le libellé autour du milieu du lien";

    /// <summary>Largeur de la zone de clic autour du trait : un trait fin se sélectionne sans viser au pixel près.</summary>
    public const double HitThickness = 12;

    private readonly WpfPath _path = new()
    {
        StrokeDashCap = PenLineCap.Round,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round,
        StrokeLineJoin = PenLineJoin.Round,
        Cursor = Cursors.Hand
    };
    /// <summary>Zone de clic : le tracé du trait, transparent et plus large.</summary>
    private readonly WpfPath _hitArea = new()
    {
        Stroke = Brushes.Transparent,
        StrokeThickness = HitThickness,
        StrokeLineJoin = PenLineJoin.Round,
        Cursor = Cursors.Hand
    };
    private readonly WpfPolygon _startArrow = new() { IsHitTestVisible = false };
    private readonly WpfPolygon _endArrow = new() { IsHitTestVisible = false };
    private readonly TextBlock _label = new()
    {
        FontSize = LabelFontSize,
        Padding = new Thickness(
            EdgeLabelStyle.HorizontalPadding, EdgeLabelStyle.VerticalPadding,
            EdgeLabelStyle.HorizontalPadding, EdgeLabelStyle.VerticalPadding),
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = EdgeLabelStyle.MaximumWidth,
        Cursor = Cursors.SizeAll,
        ToolTip = LabelToolTip
    };
    private EdgeViewModel? _edge;

    public EdgeElement()
    {
        _label.SetResourceReference(TextBlock.ForegroundProperty, ThemePalette.EdgeLabelBrush);
        _label.SetResourceReference(TextBlock.BackgroundProperty, ThemePalette.SurfaceBrush);
        Children.Add(_hitArea);
        Children.Add(_path);
        Children.Add(_startArrow);
        Children.Add(_endArrow);
        Children.Add(_label);
        DataContextChanged += OnDataContextChanged;
    }

    public EdgeViewModel? Edge => _edge;

    /// <summary>Vrai si l’élément visé est le trait du lien.</summary>
    public bool IsStroke(object element) => ReferenceEquals(element, _path) || ReferenceEquals(element, _hitArea);

    /// <summary>Vrai si l’élément visé est le libellé du lien.</summary>
    public bool IsLabel(object element) => ReferenceEquals(element, _label);

    /// <summary>Rectangle occupé par le libellé (export d’image), ou null.</summary>
    public Rect? LabelBounds => _label.Visibility == Visibility.Visible
        ? new Rect(GetLeft(_label), GetTop(_label), _label.DesiredSize.Width, _label.DesiredSize.Height)
        : null;

    public System.Windows.Media.Geometry? StrokeGeometry => _path.Data;

    public IEnumerable<Point> VisibleArrowPoints =>
        new[] { _startArrow, _endArrow }
            .Where(arrow => arrow.Visibility == Visibility.Visible)
            .SelectMany(arrow => arrow.Points);

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_edge is not null)
            _edge.PropertyChanged -= OnEdgePropertyChanged;
        _edge = e.NewValue as EdgeViewModel;
        if (_edge is null)
            return;

        _edge.PropertyChanged += OnEdgePropertyChanged;
        Update();
    }

    private void OnEdgePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EdgeViewModel.ZIndex) || e.PropertyName == nameof(EdgeViewModel.EditHandles))
            return;
        if (e.PropertyName == nameof(EdgeViewModel.StrokeThickness))
        {
            _path.StrokeThickness = _edge?.StrokeThickness ?? 2;
            return;
        }
        Update();
    }

    private void Update()
    {
        if (_edge is not { } edge)
            return;

        if (edge.Shape is not { } shape)
        {
            Visibility = Visibility.Collapsed;
            return;
        }

        Visibility = Visibility.Visible;
        var stroke = DiagramBrushes.Line(edge.StrokeColor, edge.StrokeStyle);
        _path.Data = WpfGeometry.CreateStroke(shape.Figure);
        _hitArea.Data = _path.Data;
        _path.Stroke = stroke;
        _path.StrokeDashArray = DiagramBrushes.DashArray(edge.StrokeStyle);
        _path.StrokeThickness = edge.StrokeThickness;

        _startArrow.Points = WpfGeometry.CreateArrow(shape.StartArrow);
        _startArrow.Fill = stroke;
        _startArrow.Visibility = shape.IsStartArrowVisible ? Visibility.Visible : Visibility.Collapsed;
        _endArrow.Points = WpfGeometry.CreateArrow(shape.EndArrow);
        _endArrow.Fill = stroke;
        _endArrow.Visibility = shape.IsEndArrowVisible ? Visibility.Visible : Visibility.Collapsed;

        if (!edge.HasLabel)
        {
            _label.Visibility = Visibility.Collapsed;
            return;
        }

        _label.Visibility = Visibility.Visible;
        _label.Text = edge.Label;
        if (DiagramView.GetDiagram(this) is { } diagram)
            _label.FontFamily = new FontFamily(diagram.Appearance.DiagramFontFamily);
        _label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        SetLeft(_label, shape.LabelCenter.X - _label.DesiredSize.Width / 2);
        SetTop(_label, shape.LabelCenter.Y - _label.DesiredSize.Height / 2);
    }

    /// <summary>Recalcule après l’arrivée dans l’arbre visuel (police du diagramme héritée).</summary>
    protected override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        Update();
    }
}
