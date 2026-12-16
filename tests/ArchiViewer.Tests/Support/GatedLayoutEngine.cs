using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Tests.Support;

/// <summary>
/// Moteur qui attend un signal du test (ou l’annulation) avant de rendre ses positions ; il publie d’abord
/// <see cref="ProgressToReport"/>, s’il y en a un.
/// </summary>
internal sealed class GatedLayoutEngine : ILayoutEngine, IDisposable
{
    private readonly ManualResetEventSlim _release = new();

    public ManualResetEventSlim Started { get; } = new();
    public string Id => "attente";
    public string DisplayName => "Attente";

    /// <summary>Avancement publié avant l’attente.</summary>
    public LayoutProgress? ProgressToReport { get; init; }

    public void Release() => _release.Set();

    public LayoutResult Compute(
        DiagramDocument document,
        CancellationToken cancellationToken = default,
        IProgress<LayoutProgress>? progress = null,
        LayoutRecording? recording = null)
    {
        if (ProgressToReport is { } update)
            progress?.Report(update);
        Started.Set();
        _release.Wait(cancellationToken);
        return new LayoutResult(document.Nodes.ToDictionary(node => node.Id, node => new Point2D(node.X, 500)));
    }

    public void Dispose()
    {
        _release.Dispose();
        Started.Dispose();
    }
}
