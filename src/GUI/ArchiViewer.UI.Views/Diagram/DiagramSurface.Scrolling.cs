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

    /// <summary>Marge laissée autour d’une zone montrée en entier, en pixels de la vue.</summary>
    private const double ShowAreaMargin = 40;

    /// <summary>
    /// Montre toute la zone demandée, centrée : zoom ajusté (jamais au-delà de 100 %), canevas agrandi s’il le faut.
    /// </summary>
    private void Diagram_ShowAreaRequested(object? sender, Rect2D area)
    {
        if (!IsVisible || !_navigationReady || Scroller.ViewportWidth <= 0 || Scroller.ViewportHeight <= 0)
        {
            _pendingArea = area;
            _recenterPending = true;
            return;
        }
        ShowArea(area);
    }

    private void ShowArea(Rect2D area)
    {
        if (Diagram is not { } diagram || Scroller.ViewportWidth <= 0 || Scroller.ViewportHeight <= 0)
            return;

        var viewport = new Size2D(Scroller.ViewportWidth, Scroller.ViewportHeight);
        var fit = Math.Min(
            (viewport.Width - 2 * ShowAreaMargin) / Math.Max(1, area.Width),
            (viewport.Height - 2 * ShowAreaMargin) / Math.Max(1, area.Height));
        RunExpanding(() =>
        {
            var zoom = diagram.SetZoom(Math.Min(1, fit));
            var center = new Point2D(area.X + area.Width / 2, area.Y + area.Height / 2);
            var growth = CanvasExtent.ForView(
                center, new Point2D(viewport.Width / 2, viewport.Height / 2), viewport, zoom, diagram.CanvasSize);
            diagram.ExpandCanvas(growth);
            Scroller.UpdateLayout();
            Scroller.ScrollToHorizontalOffset((center.X + growth.PrependX) * zoom - viewport.Width / 2);
            Scroller.ScrollToVerticalOffset((center.Y + growth.PrependY) * zoom - viewport.Height / 2);
        });
    }

    /// <summary>
    /// Agrandit le canevas autour des formes, puis centre la vue sur leur centre moyen. Un diagramme seulement regardé
    /// (relecture) est montré en entier.
    /// </summary>
    private void Recenter()
    {
        if (Diagram is not { } diagram)
            return;
        if (diagram.IsViewOnly && CanvasExtent.GetContentBounds(diagram.Editor.Document.Nodes) is { } content)
        {
            ShowArea(content);
            return;
        }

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
