using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.Tests.Support;

/// <summary>Export PNG factice, sans écriture.</summary>
internal sealed class FakeImageExporter : IDiagramImageExporter
{
    public string FormatName => "PNG";
    public string FileFilter => "Image PNG (*.png)|*.png";
    public string DefaultExtension => ".png";
    public void Export(DiagramViewModel diagram, string path) { }
}
