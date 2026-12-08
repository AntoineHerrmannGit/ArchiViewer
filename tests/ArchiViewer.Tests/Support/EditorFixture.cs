using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing;
using ArchiViewer.Editing.Changes;
using ArchiViewer.Geometry.Edges;

namespace ArchiViewer.Tests.Support;

/// <summary>Éditeur réel avec mesure simulée, et journal de ses événements.</summary>
public sealed class EditorFixture
{
    public EditorFixture()
    {
        Editor = new DiagramEditor(new EdgeShapeBuilder(EdgeRouterCatalog.CreateDefault()), Measurer);
        Editor.Changed += (_, change) => Changes.Add(change);
        Editor.HistoryChanged += (_, _) => HistoryChanges++;
    }

    public FakeTextMeasurer Measurer { get; } = new();
    public DiagramEditor Editor { get; }
    public List<DiagramChangedEventArgs> Changes { get; } = [];
    public int HistoryChanges { get; private set; }

    public DiagramNode Node(double x = 100, double y = 100, Guid? group = null) => new() { X = x, Y = y, GroupId = group };

    public DiagramEdge Edge(DiagramNode source, params DiagramNode[] targets)
    {
        var edge = new DiagramEdge { SourceId = source.Id };
        edge.SetTargetIds(targets.Select(target => target.Id).ToList());
        return edge;
    }

    /// <summary>Charge un document et oublie les événements de chargement.</summary>
    public void Load(IEnumerable<DiagramNode> nodes, IEnumerable<DiagramEdge>? edges = null)
    {
        Editor.Load(new DiagramDocument { Nodes = nodes.ToList(), Edges = edges?.ToList() ?? [] });
        Changes.Clear();
        HistoryChanges = 0;
    }
}
