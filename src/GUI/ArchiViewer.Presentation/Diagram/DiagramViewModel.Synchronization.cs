using System.ComponentModel;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.Changes;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.Presentation.Diagram;

public sealed partial class DiagramViewModel
{
    // ----- Synchronisation avec le document -----

    private void OnEditorChanged(object? sender, DiagramChangedEventArgs change)
    {
        if (change.DocumentReplaced)
        {
            RebuildItems();
        }
        else
        {
            foreach (var nodeId in change.NodeIds)
                SyncNode(nodeId);
            foreach (var edgeId in change.EdgeIds)
                SyncEdge(edgeId);
            if (change.LayersChanged)
            {
                foreach (var item in Items)
                    item.UpdateZIndex();
            }
        }

        Selection.Prune(Editor.Index.ContainsNode, Editor.Index.ContainsEdge);
        DocumentChanged?.Invoke(this, change);
    }

    private void RebuildItems()
    {
        _editingNode = null;
        _nodes.Clear();
        _edges.Clear();
        Items.Clear();
        foreach (var edge in Editor.Document.Edges)
            AddEdgeItem(edge);
        foreach (var node in Editor.Document.Nodes)
            AddNodeItem(node);
        ApplySelectionFlags();
    }

    private void SyncNode(Guid nodeId)
    {
        var exists = Editor.Index.TryGetNode(nodeId, out var node);
        if (_nodes.TryGetValue(nodeId, out var item))
        {
            if (exists && ReferenceEquals(item.Node, node))
            {
                item.Refresh();
                return;
            }
            _nodes.Remove(nodeId);
            Items.Remove(item);
        }
        if (exists)
            AddNodeItem(node!).IsSelected = Selection.NodeIds.Contains(nodeId);
    }

    private void SyncEdge(Guid edgeId)
    {
        var exists = Editor.Index.TryGetEdge(edgeId, out var edge);
        if (_edges.TryGetValue(edgeId, out var item))
        {
            if (exists && ReferenceEquals(item.Edge, edge))
            {
                item.Update(Editor.GetEdgeShape(edgeId));
                return;
            }
            _edges.Remove(edgeId);
            Items.Remove(item);
        }
        if (exists)
            AddEdgeItem(edge!).IsSelected = Selection.EdgeId == edgeId;
    }

    private NodeViewModel AddNodeItem(DiagramNode node)
    {
        NodeViewModel? item = null;
        item = new NodeViewModel(node, Appearance, text => OnTitleEdited(item!, text));
        item.Refresh();
        _nodes.Add(node.Id, item);
        Items.Add(item);
        return item;
    }

    private EdgeViewModel AddEdgeItem(DiagramEdge edge)
    {
        var item = new EdgeViewModel(edge);
        item.Update(Editor.GetEdgeShape(edge.Id));
        _edges.Add(edge.Id, item);
        Items.Add(item);
        return item;
    }

    public bool TryGetNodeItem(Guid nodeId, out NodeViewModel item) => _nodes.TryGetValue(nodeId, out item!);

    public bool TryGetEdgeItem(Guid edgeId, out EdgeViewModel item) => _edges.TryGetValue(edgeId, out item!);

    private void OnSelectionChanged()
    {
        EmbeddedImageFileName = null;
        ApplySelectionFlags();
        RaiseSelectionChanged();
    }

    private void RaiseSelectionChanged()
    {
        GroupCommand.NotifyCanExecuteChanged();
        UngroupCommand.NotifyCanExecuteChanged();
        ChooseImageCommand.NotifyCanExecuteChanged();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplySelectionFlags()
    {
        foreach (var node in _nodes.Values)
            node.IsSelected = Selection.NodeIds.Contains(node.Id);
        foreach (var edge in _edges.Values)
            edge.IsSelected = Selection.EdgeId == edge.Id;
    }

    private void OnAppearanceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DiagramAppearance.IsDarkMode) or nameof(DiagramAppearance.DiagramFontFamily) or null or "")
        {
            foreach (var node in _nodes.Values)
                node.Refresh();
            foreach (var edge in _edges.Values)
                edge.Refresh();
        }
    }
}
