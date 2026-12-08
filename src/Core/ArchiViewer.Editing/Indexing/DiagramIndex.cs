using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Editing.Indexing;

/// <summary>Index du document : formes et liens par identifiant, liens adjacents à chaque forme.</summary>
public sealed class DiagramIndex
{
    private readonly Dictionary<Guid, DiagramNode> _nodes = [];
    private readonly Dictionary<Guid, DiagramEdge> _edges = [];
    private readonly Dictionary<Guid, List<DiagramEdge>> _edgesByNode = [];

    /// <summary>Reconstruit l’index (après toute modification de structure).</summary>
    public void Rebuild(DiagramDocument document)
    {
        _nodes.Clear();
        _edges.Clear();
        _edgesByNode.Clear();
        foreach (var node in document.Nodes)
        {
            _nodes[node.Id] = node;
            _edgesByNode[node.Id] = [];
        }

        foreach (var edge in document.Edges)
        {
            _edges[edge.Id] = edge;
            foreach (var nodeId in edge.GetTargetIds().Prepend(edge.SourceId).Distinct())
            {
                if (_edgesByNode.TryGetValue(nodeId, out var adjacent))
                    adjacent.Add(edge);
            }
        }
    }

    public bool TryGetNode(Guid id, out DiagramNode node) => _nodes.TryGetValue(id, out node!);

    public bool TryGetEdge(Guid id, out DiagramEdge edge) => _edges.TryGetValue(id, out edge!);

    public bool ContainsNode(Guid id) => _nodes.ContainsKey(id);

    public bool ContainsEdge(Guid id) => _edges.ContainsKey(id);

    /// <summary>Liens dont la forme est la source ou une cible.</summary>
    public IReadOnlyList<DiagramEdge> GetAdjacentEdges(Guid nodeId) =>
        _edgesByNode.TryGetValue(nodeId, out var edges) ? edges : [];

    /// <summary>Source du lien, ou null si elle n’existe pas.</summary>
    public DiagramNode? GetSource(DiagramEdge edge) => _nodes.GetValueOrDefault(edge.SourceId);

    /// <summary>Cibles existantes du lien, dans l’ordre.</summary>
    public IReadOnlyList<DiagramNode> GetTargets(DiagramEdge edge) =>
        edge.GetTargetIds().Where(_nodes.ContainsKey).Select(id => _nodes[id]).ToList();
}
