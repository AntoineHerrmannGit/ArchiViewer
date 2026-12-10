using System.Collections.Concurrent;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.ShapeLibrary;
using ArchiViewer.UI.Controls.Rendering;

namespace ArchiViewer.App.Services;

/// <summary>
/// Image d’une forme de bibliothèque : fond transparent, icône au trait centrée en haut, dans la couleur du contour.
/// Rendue en double résolution pour rester nette au zoom, et mise en cache (le même tableau sert à chaque ajout).
/// </summary>
public sealed class WpfShapeImageRenderer : IShapeImageRenderer
{
    /// <summary>Côté de l’icône dans la forme.</summary>
    public const double IconSize = 34;

    /// <summary>Distance entre le haut de la forme et l’icône.</summary>
    public const double IconTop = 12;

    private const double Resolution = 2;
    private const double StrokeWidth = 1.8;

    private readonly ConcurrentDictionary<ShapeTemplate, byte[]> _images = new();

    public byte[] Render(ShapeTemplate template) => _images.GetOrAdd(template, Draw);

    private static byte[] Draw(ShapeTemplate template)
    {
        var pen = new Pen(DiagramBrushes.Solid(template.BorderColor), StrokeWidth)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();

        var factor = IconSize / IconGeometry.BoxSize;
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            var transform = new TransformGroup();
            transform.Children.Add(new ScaleTransform(factor, factor));
            transform.Children.Add(new TranslateTransform((template.Width - IconSize) / 2, IconTop));
            transform.Children.Add(new ScaleTransform(Resolution, Resolution));
            context.PushTransform(transform);
            context.DrawGeometry(null, pen, IconGeometry.Parse(template.IconData));
        }

        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(template.Width * Resolution),
            (int)Math.Ceiling(template.Height * Resolution),
            96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }
}
