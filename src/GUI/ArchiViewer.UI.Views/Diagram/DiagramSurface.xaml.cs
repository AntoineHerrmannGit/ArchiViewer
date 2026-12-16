using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Diagram;

namespace ArchiViewer.UI.Views.Diagram;

/// <summary>
/// Canevas du diagramme. Le code-behind ne fait que traduire la souris, la molette et le défilement
/// en appels au <see cref="DiagramViewModel"/> ; l’extension du canevas et le zoom suivent les mêmes règles qu’avant.
/// </summary>
public partial class DiagramSurface : UserControl
{
    private const double ExportMargin = 32;
    private const double EditHandleSize = 12;
    private const double EndHandleSize = 11;
    private const double AnchorSize = 7;
    private const double HighlightedAnchorSize = 13;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DiagramViewModel, DiagramSurface> Surfaces = new();

    private DiagramViewModel? _diagram;
    private Canvas? _itemsCanvas;
    private bool _navigationReady;
    private bool _isExpanding;
    private bool _recenterPending;

    /// <summary>Zone demandée avant que la vue ait une taille : montrée à la place du recentrage.</summary>
    private Rect2D? _pendingArea;
    private bool _isPanning;
    private Point _panLastPosition;
    private Point _lastPointerPosition;
    private readonly List<Ellipse> _editHandles = [];
    private readonly List<Rectangle> _endHandles = [];

    public DiagramSurface()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
        Scroller.SizeChanged += Scroller_SizeChanged;
        IsVisibleChanged += OnIsVisibleChanged;

        Host.MouseLeftButtonDown += Host_MouseLeftButtonDown;
        Host.MouseMove += Host_MouseMove;
        Host.MouseLeftButtonUp += Host_MouseLeftButtonUp;
        Host.LostMouseCapture += Host_LostMouseCapture;
        Host.ContextMenuOpening += Host_ContextMenuOpening;
        Scroller.PreviewMouseWheel += Scroller_PreviewMouseWheel;
        Scroller.PreviewMouseLeftButtonDown += Scroller_PreviewMouseLeftButtonDown;
        Scroller.PreviewMouseMove += Scroller_PreviewMouseMove;
        Scroller.PreviewMouseLeftButtonUp += Scroller_PreviewMouseLeftButtonUp;
        Scroller.ScrollChanged += Scroller_ScrollChanged;
    }

    private DiagramViewModel? Diagram => _diagram;

    /// <summary>Canevas qui affiche ce diagramme, ou null s’il n’est pas affiché.</summary>
    public static DiagramSurface? FindFor(DiagramViewModel diagram) => Surfaces.TryGetValue(diagram, out var surface) ? surface : null;

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_diagram is not null)
        {
            _diagram.PropertyChanged -= Diagram_PropertyChanged;
            _diagram.RecenterRequested -= Diagram_RecenterRequested;
            _diagram.ShowAreaRequested -= Diagram_ShowAreaRequested;
            _diagram.SelectionChanged -= Diagram_ContentChanged;
            _diagram.DocumentChanged -= Diagram_ContentChanged;
        }

        if (_diagram is not null)
            Surfaces.Remove(_diagram);
        _diagram = e.NewValue as DiagramViewModel;
        if (_diagram is not null)
            Surfaces.AddOrUpdate(_diagram, this);
        DiagramView.SetDiagram(Host, _diagram);
        if (_diagram is null)
            return;

        _diagram.PropertyChanged += Diagram_PropertyChanged;
        _diagram.RecenterRequested += Diagram_RecenterRequested;
        _diagram.ShowAreaRequested += Diagram_ShowAreaRequested;
        _diagram.SelectionChanged += Diagram_ContentChanged;
        _diagram.DocumentChanged += Diagram_ContentChanged;
        UpdateCursors();
        UpdateEditHandles();
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => ScheduleRecenter();

    /// <summary>Un onglet masqué n’a pas de taille : le recentrage attend qu’il soit affiché.</summary>
    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible && _recenterPending)
            ScheduleRecenter();
    }

    private void ScheduleRecenter()
    {
        if (!IsVisible)
        {
            _recenterPending = true;
            return;
        }

        _recenterPending = false;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (!IsVisible)
            {
                _recenterPending = true;
                return;
            }
            Scroller.UpdateLayout();
            if (_pendingArea is { } area)
            {
                _pendingArea = null;
                ShowArea(area);
            }
            else
            {
                Recenter();
            }
            _navigationReady = true;
        });
    }

    private void ItemsCanvas_Loaded(object sender, RoutedEventArgs e) => _itemsCanvas = (Canvas)sender;

    // ----- Affichage dépendant du ViewModel -----

    private void Diagram_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(DiagramViewModel.IsHandMode):
            case nameof(DiagramViewModel.IsConnectionMode):
                UpdateCursors();
                break;
            case nameof(DiagramViewModel.MarqueeBounds):
                UpdateMarquee();
                break;
            case nameof(DiagramViewModel.LinePreview):
                UpdateLinkPreview();
                break;
            case nameof(DiagramViewModel.AnchorHints):
                UpdateAnchorHints();
                break;
        }
    }

    private void Diagram_ContentChanged(object? sender, EventArgs e) => UpdateEditHandles();

    private void UpdateCursors()
    {
        if (Diagram is not { } diagram)
            return;

        Host.Cursor = diagram.IsConnectionMode ? Cursors.Cross : diagram.IsHandMode ? Cursors.Hand : Cursors.Arrow;
        DiagramView.SetNodeCursor(Host, diagram.IsConnectionMode ? Cursors.Cross : diagram.IsHandMode ? Cursors.Hand : Cursors.SizeAll);
    }

    private void UpdateMarquee()
    {
        if (Diagram is { IsMarqueeVisible: true, MarqueeBounds: { } bounds })
        {
            Canvas.SetLeft(Marquee, bounds.X);
            Canvas.SetTop(Marquee, bounds.Y);
            Marquee.Width = bounds.Width;
            Marquee.Height = bounds.Height;
            Marquee.Visibility = Visibility.Visible;
        }
        else
        {
            Marquee.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>Trait provisoire d’un lien en cours de création ou d’une extrémité déplacée.</summary>
    private void UpdateLinkPreview()
    {
        if (Diagram is { LinePreview: { } line })
        {
            (LinkPreview.X1, LinkPreview.Y1, LinkPreview.X2, LinkPreview.Y2) = (line.From.X, line.From.Y, line.To.X, line.To.Y);
            LinkPreview.Visibility = Visibility.Visible;
        }
        else
        {
            LinkPreview.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>Points d’attache proposés sur la forme visée ; celui qui aimante la souris est plus gros et plein.</summary>
    private void UpdateAnchorHints()
    {
        AnchorLayer.Children.Clear();
        if (Diagram is not { AnchorHints: { } hints })
            return;

        foreach (var point in hints.Points)
            AnchorLayer.Children.Add(AnchorDot(point, AnchorSize, filled: false));
        if (hints.Highlight is { } highlight)
            AnchorLayer.Children.Add(AnchorDot(highlight, HighlightedAnchorSize, filled: true));
    }

    private static Ellipse AnchorDot(Point2D center, double size, bool filled)
    {
        var dot = new Ellipse { Width = size, Height = size, StrokeThickness = 1.5 };
        dot.SetResourceReference(Shape.StrokeProperty, "Accent");
        if (filled)
            dot.SetResourceReference(Shape.FillProperty, "Accent");
        else
            dot.Fill = Brushes.White;
        Canvas.SetLeft(dot, center.X - size / 2);
        Canvas.SetTop(dot, center.Y - size / 2);
        return dot;
    }

    /// <summary>
    /// Poignées d’édition du lien sélectionné : une par point de spline ou par segment Manhattan, et un carré à chaque
    /// extrémité. Chacune garde dans <see cref="FrameworkElement.Tag"/> ce que le geste transmet : l’indice de la
    /// poignée, ou vrai pour l’extrémité de la source.
    /// </summary>
    private void UpdateEditHandles()
    {
        UpdateEndHandles();
        var handles = Diagram is { Selection.EdgeId: { } edgeId } diagram && diagram.TryGetEdgeItem(edgeId, out var edge)
            ? edge.EditHandles
            : [];
        while (_editHandles.Count < handles.Count)
        {
            var ellipse = new Ellipse
            {
                Width = EditHandleSize, Height = EditHandleSize, Fill = Brushes.White, StrokeThickness = 2, Cursor = Cursors.SizeAll
            };
            ellipse.SetResourceReference(Shape.StrokeProperty, "Accent");
            Overlay.Children.Add(ellipse);
            _editHandles.Add(ellipse);
        }
        for (var index = 0; index < _editHandles.Count; index++)
        {
            var ellipse = _editHandles[index];
            if (index >= handles.Count)
            {
                ellipse.Visibility = Visibility.Collapsed;
                continue;
            }
            ellipse.Tag = handles[index].Index;
            Canvas.SetLeft(ellipse, handles[index].Position.X - EditHandleSize / 2);
            Canvas.SetTop(ellipse, handles[index].Position.Y - EditHandleSize / 2);
            ellipse.Visibility = Visibility.Visible;
        }
    }

    private void UpdateEndHandles()
    {
        var handles = Diagram is { Selection.EdgeId: { } edgeId } diagram && diagram.TryGetEdgeItem(edgeId, out var edge)
            ? edge.EndHandles
            : [];
        while (_endHandles.Count < handles.Count)
        {
            var square = new Rectangle
            {
                Width = EndHandleSize, Height = EndHandleSize, Fill = Brushes.White, StrokeThickness = 2, Cursor = Cursors.Cross,
                ToolTip = "Glissez vers un point d’attache ou une autre forme"
            };
            square.SetResourceReference(Shape.StrokeProperty, "Accent");
            Overlay.Children.Add(square);
            _endHandles.Add(square);
        }
        for (var index = 0; index < _endHandles.Count; index++)
        {
            var square = _endHandles[index];
            if (index >= handles.Count)
            {
                square.Visibility = Visibility.Collapsed;
                continue;
            }
            square.Tag = handles[index].IsSource;
            Canvas.SetLeft(square, handles[index].Position.X - EndHandleSize / 2);
            Canvas.SetTop(square, handles[index].Position.Y - EndHandleSize / 2);
            square.Visibility = Visibility.Visible;
        }
    }

    // ----- Outils -----

    private static T? FindAncestor<T>(object? source) where T : DependencyObject
    {
        var current = source as DependencyObject;
        while (current is not null)
        {
            if (current is T match)
                return match;
            current = current is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }
        return null;
    }

    private static IEnumerable<T> FindChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match)
                yield return match;
            foreach (var descendant in FindChildren<T>(child))
                yield return descendant;
        }
    }
}
