using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.UI.Controls.Themes;
using ArchiViewer.UI.Views.Menus;
using ArchiViewer.UI.Views.Rendering;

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
            Recenter();
            _navigationReady = true;
        });
    }

    private void ItemsCanvas_Loaded(object sender, RoutedEventArgs e) => _itemsCanvas = (Canvas)sender;

    // ----- Souris -----

    private Point2D PointerPosition(MouseEventArgs e) => e.GetPosition(Host).ToPoint2D();

    private void Host_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Diagram is not { } diagram)
            return;

        var position = PointerPosition(e);
        _lastPointerPosition = e.GetPosition(Host);
        var capture = false;
        if (e.OriginalSource is Rectangle { Tag: bool isSource } square && _endHandles.Contains(square) &&
            diagram.Selection.EdgeId is { } endEdge)
        {
            capture = diagram.PointerDownOnEdgeEnd(endEdge, isSource, position);
        }
        else if (e.OriginalSource is Ellipse { Tag: int handle } ellipse && _editHandles.Contains(ellipse) &&
            diagram.Selection.EdgeId is { } handleEdge)
        {
            capture = diagram.PointerDownOnEditHandle(handleEdge, handle, position);
        }
        else if (FindAncestor<NodeElement>(e.OriginalSource) is { Node: { } node })
        {
            capture = diagram.PointerDownOnNode(node.Id, position,
                (Keyboard.Modifiers & ModifierKeys.Control) != 0, e.ClickCount);
        }
        else if (FindAncestor<EdgeElement>(e.OriginalSource) is { Edge: { } edge } edgeElement)
        {
            if (edgeElement.IsLabel(e.OriginalSource))
                capture = diagram.PointerDownOnEdgeLabel(edge.Id, position);
            else
                diagram.PointerDownOnEdge(edge.Id);
        }
        else if (ReferenceEquals(e.OriginalSource, _itemsCanvas))
        {
            capture = diagram.PointerDownOnCanvas(position);
        }
        else
        {
            return;
        }

        if (capture)
            Host.CaptureMouse();
        e.Handled = true;
    }

    private void Host_MouseMove(object sender, MouseEventArgs e)
    {
        if (Diagram is { IsGestureActive: false } hovered && e.LeftButton == MouseButtonState.Released)
        {
            hovered.PointerHover(PointerPosition(e));
            return;
        }
        if (Diagram is not { IsGestureActive: true } diagram || e.LeftButton != MouseButtonState.Pressed)
            return;

        _lastPointerPosition = e.GetPosition(Host);
        diagram.PointerMove(PointerPosition(e));
        UpdateMarquee();
        e.Handled = true;
    }

    private void Host_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (Diagram is not { IsGestureActive: true } diagram)
            return;

        diagram.PointerUp(PointerPosition(e));
        UpdateMarquee();
        if (Host.IsMouseCaptured)
            Host.ReleaseMouseCapture();
        e.Handled = true;
    }

    /// <summary>Capture perdue (fenêtre désactivée…) : le geste se termine là où il en était.</summary>
    private void Host_LostMouseCapture(object sender, MouseEventArgs e)
    {
        if (Diagram is not { IsGestureActive: true } diagram)
            return;

        diagram.PointerUp(_lastPointerPosition.ToPoint2D());
        UpdateMarquee();
    }

    private void Host_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (Diagram is not { } diagram)
            return;

        var items = FindAncestor<NodeElement>(e.OriginalSource) is { Node: { } node }
            ? diagram.OpenNodeContextMenu(node.Id)
            : FindAncestor<EdgeElement>(e.OriginalSource) is { Edge: { } edge } element && element.IsStroke(e.OriginalSource)
                ? diagram.OpenEdgeContextMenu(edge.Id)
                : null;
        if (items is not { Count: > 0 })
            return;

        var menu = ContextMenuFactory.Create(items);
        menu.PlacementTarget = (UIElement)e.OriginalSource;
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
        e.Handled = true;
    }

    // ----- Mode main, molette -----

    private void Scroller_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Diagram is not { IsHandMode: true, IsConnectionMode: false })
            return;

        _isPanning = true;
        _panLastPosition = e.GetPosition(Scroller);
        Scroller.CaptureMouse();
        e.Handled = true;
    }

    private void Scroller_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isPanning || e.LeftButton != MouseButtonState.Pressed)
            return;

        var position = e.GetPosition(Scroller);
        var delta = position - _panLastPosition;
        Scroller.ScrollToHorizontalOffset(Scroller.HorizontalOffset - delta.X);
        Scroller.ScrollToVerticalOffset(Scroller.VerticalOffset - delta.Y);
        _panLastPosition = position;
        e.Handled = true;
    }

    private void Scroller_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isPanning)
            return;

        _isPanning = false;
        Scroller.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void Scroller_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Diagram is not { } diagram)
            return;

        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            ZoomAt(diagram.Zoom + (e.Delta > 0 ? DiagramViewModel.ZoomStep : -DiagramViewModel.ZoomStep), e.GetPosition(Scroller));
            e.Handled = true;
        }
        else if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
        {
            var distance = SystemParameters.WheelScrollLines > 0
                ? SystemParameters.WheelScrollLines * 48
                : Scroller.ViewportWidth;
            Scroller.ScrollToHorizontalOffset(Scroller.HorizontalOffset - Math.Sign(e.Delta) * distance);
            e.Handled = true;
        }
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e) => ZoomAtViewportCenter(DiagramViewModel.ZoomStep);

    private void ZoomOut_Click(object sender, RoutedEventArgs e) => ZoomAtViewportCenter(-DiagramViewModel.ZoomStep);

    /// <summary>Zoom des boutons − et + : le centre de la vue reste en place.</summary>
    private void ZoomAtViewportCenter(double step)
    {
        if (Diagram is { } diagram)
            ZoomAt(diagram.Zoom + step, new Point(Scroller.ViewportWidth / 2, Scroller.ViewportHeight / 2));
    }

    /// <summary>Zoom autour d’un point de la vue : ce point reste sous le pointeur.</summary>
    private void ZoomAt(double zoom, Point viewportPosition)
    {
        if (Diagram is not { } diagram)
            return;

        var canvasPosition = new Point(
            (Scroller.HorizontalOffset + viewportPosition.X) / diagram.Zoom,
            (Scroller.VerticalOffset + viewportPosition.Y) / diagram.Zoom);
        RunExpanding(() =>
        {
            var applied = diagram.SetZoom(zoom);
            // Le canevas doit couvrir la vue pour que le point visé reste en place (dézoom).
            var growth = CanvasExtent.ForView(
                canvasPosition.ToPoint2D(), viewportPosition.ToPoint2D(),
                new Size2D(Scroller.ViewportWidth, Scroller.ViewportHeight), applied, diagram.CanvasSize);
            diagram.ExpandCanvas(growth);
            Scroller.UpdateLayout();
            Scroller.ScrollToHorizontalOffset((canvasPosition.X + growth.PrependX) * applied - viewportPosition.X);
            Scroller.ScrollToVerticalOffset((canvasPosition.Y + growth.PrependY) * applied - viewportPosition.Y);
        });
    }

    /// <summary>Vue agrandie (fenêtre, panneaux) : le canevas s’étend pour la couvrir, le centre restant en place.</summary>
    private void Scroller_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (Diagram is not { } diagram || !_navigationReady || _isExpanding)
            return;

        var center = new Point(Scroller.ViewportWidth / 2, Scroller.ViewportHeight / 2);
        ZoomAt(diagram.Zoom, center);
    }

    // ----- Défilement et extension du canevas -----

    private void Scroller_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (Diagram is not { } diagram)
            return;

        UpdateViewportCenter();
        if (!_navigationReady || _isExpanding)
            return;

        var growth = CanvasExtent.ForScroll(
            e.HorizontalChange, e.VerticalChange, e.HorizontalOffset, e.VerticalOffset,
            new Size2D(e.ViewportWidth, e.ViewportHeight), new Size2D(e.ExtentWidth, e.ExtentHeight), diagram.Zoom);
        if (growth.IsEmpty)
            return;

        var horizontalOffset = e.HorizontalOffset;
        var verticalOffset = e.VerticalOffset;
        RunExpanding(() =>
        {
            diagram.ExpandCanvas(growth);
            Scroller.UpdateLayout();
            Scroller.ScrollToHorizontalOffset(horizontalOffset + growth.PrependX * diagram.Zoom);
            Scroller.ScrollToVerticalOffset(verticalOffset + growth.PrependY * diagram.Zoom);
            Scroller.UpdateLayout();
        });
    }

    private void UpdateViewportCenter()
    {
        if (Diagram is not { } diagram)
            return;

        diagram.ViewportCenter = new Point2D(
            (Scroller.HorizontalOffset + Scroller.ViewportWidth / 2) / diagram.Zoom,
            (Scroller.VerticalOffset + Scroller.ViewportHeight / 2) / diagram.Zoom);
    }

    private void Diagram_RecenterRequested(object? sender, EventArgs e)
    {
        if (!IsVisible)
        {
            _recenterPending = true;
            return;
        }
        Scroller.UpdateLayout();
        Recenter();
    }

    /// <summary>Agrandit le canevas autour des formes, puis centre la vue sur leur centre moyen.</summary>
    private void Recenter()
    {
        if (Diagram is not { } diagram)
            return;

        var viewport = new Size2D(Scroller.ViewportWidth, Scroller.ViewportHeight);
        var growth = CanvasExtent.ForContent(CanvasExtent.GetContentBounds(diagram.Editor.Document.Nodes), viewport, diagram.Zoom, diagram.CanvasSize);
        if (!growth.IsEmpty)
        {
            RunExpanding(() =>
            {
                diagram.ExpandCanvas(growth);
                Scroller.UpdateLayout();
            });
        }

        // Le canevas couvre aussi toute la vue centrée (canevas vide ou plus petit que la fenêtre).
        var center = diagram.GetRecenterPoint();
        var cover = CanvasExtent.ForView(
            center, new Point2D(viewport.Width / 2, viewport.Height / 2), viewport, diagram.Zoom, diagram.CanvasSize);
        if (!cover.IsEmpty)
        {
            RunExpanding(() =>
            {
                diagram.ExpandCanvas(cover);
                Scroller.UpdateLayout();
            });
            center = diagram.GetRecenterPoint();
        }
        Scroller.ScrollToHorizontalOffset(Math.Max(0, center.X * diagram.Zoom - Scroller.ViewportWidth / 2));
        Scroller.ScrollToVerticalOffset(Math.Max(0, center.Y * diagram.Zoom - Scroller.ViewportHeight / 2));
    }

    /// <summary>Zoom à 100 % et canevas ajusté au diagramme, la vue restant centrée au même endroit.</summary>
    private void Fit_Click(object sender, RoutedEventArgs e)
    {
        if (Diagram is not { } diagram)
            return;

        var center = new Point2D(
            (Scroller.HorizontalOffset + Scroller.ViewportWidth / 2) / diagram.Zoom,
            (Scroller.VerticalOffset + Scroller.ViewportHeight / 2) / diagram.Zoom);
        diagram.SetZoom(1);
        Scroller.UpdateLayout();

        var viewport = new Size2D(Scroller.ViewportWidth / diagram.Zoom, Scroller.ViewportHeight / diagram.Zoom);
        var size = CanvasExtent.FitSize(center, viewport, CanvasExtent.GetContentBounds(diagram.Editor.Document.Nodes));
        RunExpanding(() =>
        {
            diagram.SetCanvasSize(size.Width, size.Height);
            Scroller.UpdateLayout();
            Scroller.ScrollToHorizontalOffset(Math.Max(0, center.X * diagram.Zoom - Scroller.ViewportWidth / 2));
            Scroller.ScrollToVerticalOffset(Math.Max(0, center.Y * diagram.Zoom - Scroller.ViewportHeight / 2));
            Scroller.UpdateLayout();
        });
    }

    private void RunExpanding(Action action)
    {
        var previous = _isExpanding;
        _isExpanding = true;
        try
        {
            action();
        }
        finally
        {
            _isExpanding = previous;
        }
    }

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

    // ----- Export -----

    /// <summary>
    /// Image du diagramme entier (formes, liens, libellés et flèches), à 100 %, sans grille ni poignées,
    /// avec une marge de 32 pixels sur le fond du canevas.
    /// </summary>
    /// <exception cref="InvalidOperationException">Rien à exporter.</exception>
    public BitmapSource RenderForExport()
    {
        if (Diagram is not { } diagram || _itemsCanvas is null)
            throw new InvalidOperationException("Le diagramme n’est pas affiché.");

        Items.UpdateLayout();
        var bounds = Rect.Empty;
        foreach (var node in diagram.Editor.Document.Nodes)
            bounds.Union(new Rect(node.X, node.Y, node.Width, node.Height));
        foreach (var element in FindChildren<EdgeElement>(_itemsCanvas).Where(element => element.Visibility == Visibility.Visible))
        {
            if (element.StrokeGeometry is { } geometry)
                bounds.Union(geometry.Bounds);
            if (element.LabelBounds is { } label)
                bounds.Union(label);
            foreach (var point in element.VisibleArrowPoints)
                bounds.Union(point);
        }

        if (bounds.IsEmpty || !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height))
            throw new InvalidOperationException("Le diagramme ne contient aucun élément à exporter.");

        var canvasWidth = (int)Math.Ceiling(_itemsCanvas.ActualWidth);
        var canvasHeight = (int)Math.Ceiling(_itemsCanvas.ActualHeight);
        var cropLeft = Math.Max(0, (int)Math.Floor(bounds.Left));
        var cropTop = Math.Max(0, (int)Math.Floor(bounds.Top));
        var cropRight = Math.Min(canvasWidth, (int)Math.Ceiling(bounds.Right));
        var cropBottom = Math.Min(canvasHeight, (int)Math.Ceiling(bounds.Bottom));
        if (cropRight <= cropLeft || cropBottom <= cropTop)
            throw new InvalidOperationException("Les éléments du diagramme sont hors du canevas.");

        RenderTargetBitmap source;
        try
        {
            _itemsCanvas.SetCurrentValue(Panel.BackgroundProperty, Brushes.Transparent);
            _itemsCanvas.UpdateLayout();
            source = new RenderTargetBitmap(canvasWidth, canvasHeight, 96, 96, PixelFormats.Pbgra32);
            source.Render(_itemsCanvas);
        }
        finally
        {
            _itemsCanvas.InvalidateProperty(Panel.BackgroundProperty);
        }

        var cropped = new CroppedBitmap(source, new Int32Rect(cropLeft, cropTop, cropRight - cropLeft, cropBottom - cropTop));
        cropped.Freeze();
        var width = cropped.PixelWidth + (int)(ExportMargin * 2);
        var height = cropped.PixelHeight + (int)(ExportMargin * 2);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle((Brush)FindResource(ThemePalette.CanvasSurfaceBrush), null, new Rect(0, 0, width, height));
            context.DrawImage(cropped, new Rect(ExportMargin, ExportMargin, cropped.PixelWidth, cropped.PixelHeight));
        }

        var result = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        result.Render(visual);
        result.Freeze();
        return result;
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
