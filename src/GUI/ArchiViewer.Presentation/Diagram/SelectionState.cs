namespace ArchiViewer.Presentation.Diagram;

/// <summary>
/// Sélection courante : des formes (groupes entiers) ou un lien, jamais les deux.
/// La forme principale est celle dont on affiche les propriétés quand une seule forme est choisie.
/// </summary>
public sealed class SelectionState
{
    private readonly HashSet<Guid> _nodeIds = [];

    public event EventHandler? Changed;

    public IReadOnlySet<Guid> NodeIds => _nodeIds;

    public Guid? PrimaryNodeId { get; private set; }

    public Guid? EdgeId { get; private set; }

    public bool IsEmpty => _nodeIds.Count == 0 && EdgeId is null;

    public void SelectNodes(IEnumerable<Guid> nodeIds, Guid? primaryNodeId)
    {
        _nodeIds.Clear();
        _nodeIds.UnionWith(nodeIds);
        PrimaryNodeId = primaryNodeId;
        EdgeId = null;
        RaiseChanged();
    }

    public void SelectEdge(Guid edgeId)
    {
        _nodeIds.Clear();
        PrimaryNodeId = null;
        EdgeId = edgeId;
        RaiseChanged();
    }

    public void Clear()
    {
        if (IsEmpty && PrimaryNodeId is null)
            return;

        _nodeIds.Clear();
        PrimaryNodeId = null;
        EdgeId = null;
        RaiseChanged();
    }

    /// <summary>Retire ce qui n’existe plus (après suppression, annulation…).</summary>
    public void Prune(Func<Guid, bool> nodeExists, Func<Guid, bool> edgeExists)
    {
        var changed = _nodeIds.RemoveWhere(id => !nodeExists(id)) > 0;
        if (PrimaryNodeId is { } primary && !_nodeIds.Contains(primary))
        {
            PrimaryNodeId = null;
            changed = true;
        }
        if (EdgeId is { } edge && !edgeExists(edge))
        {
            EdgeId = null;
            changed = true;
        }
        if (changed)
            RaiseChanged();
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
