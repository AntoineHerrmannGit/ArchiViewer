using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Tests.Support;

/// <summary>Moteur de mise en page factice qui place toutes les formes à l’origine.</summary>
internal sealed class FakeLayoutEngine(string id) : ILayoutEngine
{
    public string Id => id;
    public string DisplayName => id;
    public LayoutResult Compute(
        DiagramDocument document,
        CancellationToken cancellationToken = default,
        IProgress<LayoutProgress>? progress = null,
        LayoutRecording? recording = null) =>
        new(document.Nodes.ToDictionary(node => node.Id, _ => new Point2D(0, 0)));
}
