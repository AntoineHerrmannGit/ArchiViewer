using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Tests.Support;

/// <summary>Moteur de mise en page qui ne trouve aucune amélioration.</summary>
internal sealed class NoImprovementEngine : ILayoutEngine
{
    public string Id => "aucun";
    public string DisplayName => "Aucun";

    public LayoutResult Compute(
        DiagramDocument document,
        CancellationToken cancellationToken = default,
        IProgress<LayoutProgress>? progress = null,
        LayoutRecording? recording = null) =>
        new(new Dictionary<Guid, Point2D>(), new LayoutReport(false, 0, 0, 0, 0));
}
