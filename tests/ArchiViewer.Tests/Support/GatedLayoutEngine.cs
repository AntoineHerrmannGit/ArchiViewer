using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;

namespace ArchiViewer.Tests.Support;

/// <summary>Moteur qui attend un signal du test (ou l’annulation) avant de rendre ses positions.</summary>
internal sealed class GatedLayoutEngine : ILayoutEngine, IDisposable
{
    private readonly ManualResetEventSlim _release = new();

    public ManualResetEventSlim Started { get; } = new();
    public string Id => "attente";
    public string DisplayName => "Attente";

    public void Release() => _release.Set();

    public LayoutResult Compute(DiagramDocument document, CancellationToken cancellationToken = default)
    {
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
