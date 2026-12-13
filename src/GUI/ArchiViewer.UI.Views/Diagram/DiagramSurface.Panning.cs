using System.Windows;
using System.Windows.Input;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.UI.Views.Rendering;

namespace ArchiViewer.UI.Views.Diagram;

public partial class DiagramSurface
{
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
}
