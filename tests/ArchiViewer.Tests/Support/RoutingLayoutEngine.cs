using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Tests.Support;

/// <summary>
/// Moteur conseillé pour les diagrammes de dépendances : empile les formes en colonne et trace chaque lien par un
/// point de passage à gauche des formes.
/// </summary>
internal sealed class RoutingLayoutEngine : ILayoutEngine
{
    public string Id => "colonne";
    public string DisplayName => "Colonne";

    public bool IsRecommendedFor(DiagramKind kind) => kind == DiagramKind.Dependencies;

    public LayoutResult Compute(
        DiagramDocument document,
        CancellationToken cancellationToken = default,
        IProgress<LayoutProgress>? progress = null,
        LayoutRecording? recording = null) =>
        new(document.Nodes.Select((node, index) => (node.Id, Position: new Point2D(100, 100 + 200 * index)))
                .ToDictionary(pair => pair.Id, pair => pair.Position),
            null,
            document.Edges.ToDictionary(edge => edge.Id, _ => (IReadOnlyList<Point2D>)[new Point2D(50, 150)]));
}
