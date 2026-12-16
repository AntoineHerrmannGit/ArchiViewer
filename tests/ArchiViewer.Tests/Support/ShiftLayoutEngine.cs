using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Tests.Support;

/// <summary>Moteur de mise en page qui place toutes les formes à l’ordonnée 500.</summary>
internal sealed class ShiftLayoutEngine : ILayoutEngine
{
    public string Id => "test";
    public string DisplayName => "Test";

    public LayoutResult Compute(
        DiagramDocument document,
        CancellationToken cancellationToken = default,
        IProgress<LayoutProgress>? progress = null,
        LayoutRecording? recording = null) =>
        new(document.Nodes.ToDictionary(node => node.Id, node => new Point2D(node.X, 500)));
}
