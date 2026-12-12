using System.Windows;
using System.Windows.Controls;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Diagram;

namespace ArchiViewer.UI.Views.Diagram;

public partial class DiagramSurface
{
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
}
