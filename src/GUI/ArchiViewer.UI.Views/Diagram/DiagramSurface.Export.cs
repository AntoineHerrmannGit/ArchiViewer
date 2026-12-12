using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ArchiViewer.UI.Controls.Themes;

namespace ArchiViewer.UI.Views.Diagram;

public partial class DiagramSurface
{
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
}
