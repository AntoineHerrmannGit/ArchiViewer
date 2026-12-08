using System.Windows.Media.Imaging;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Storage;
using ArchiViewer.UI.Views.Diagram;

namespace ArchiViewer.App.Services;

/// <summary>Export PNG du diagramme affiché, écrit de façon atomique.</summary>
public sealed class PngDiagramExporter(IFileStorage storage) : IDiagramImageExporter
{
    /// <summary>Canevas affiché, renseigné par la fenêtre principale.</summary>
    public DiagramSurface? Surface { get; set; }

    public string FormatName => "PNG";

    public string FileFilter => "Image PNG (*.png)|*.png";

    public string DefaultExtension => ".png";

    public void Export(string path)
    {
        var surface = Surface ?? throw new InvalidOperationException("Le diagramme n’est pas affiché.");
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(surface.RenderForExport()));
        storage.Write(path, encoder.Save);
    }
}
