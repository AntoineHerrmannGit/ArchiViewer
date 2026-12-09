using System.Windows.Media.Imaging;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Storage;
using ArchiViewer.UI.Views.Diagram;

namespace ArchiViewer.App.Services;

/// <summary>Export PNG du canevas qui affiche le diagramme, écrit de façon atomique.</summary>
public sealed class PngDiagramExporter(IFileStorage storage) : IDiagramImageExporter
{
    public string FormatName => "PNG";

    public string FileFilter => "Image PNG (*.png)|*.png";

    public string DefaultExtension => ".png";

    public void Export(DiagramViewModel diagram, string path)
    {
        var surface = DiagramSurface.FindFor(diagram) ?? throw new InvalidOperationException("Le diagramme n’est pas affiché.");
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(surface.RenderForExport()));
        storage.Write(path, encoder.Save);
    }
}
