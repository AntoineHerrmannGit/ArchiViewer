using Models.Shapes;
using System.Windows;
using System.Windows.Controls;

namespace ArchiViewer;

public partial class MainWindow
{
    private const int ControlLayerZIndex = int.MaxValue;

    private void UpdateLayerProperties(
        bool visible, IReadOnlyCollection<DiagramNode> selectedNodes, DiagramEdge? selectedEdge)
    {
        var entries = GetLayerEntries();
        var selectedNodeIds = selectedNodes.Select(node => node.Id).ToHashSet();
        var selectedPositions = entries
            .Select((entry, index) => (entry, index))
            .Where(item => item.entry.IsEdge
                ? selectedEdge?.Id == item.entry.Id
                : selectedNodeIds.Contains(item.entry.Id))
            .Select(item => item.index)
            .ToArray();

        LayerPropertiesPanel.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        LayerInput.ItemsSource = Enumerable.Range(0, entries.Count)
            .Select(index => new LayerOption(index, GetLayerPlanLabel(index, entries.Count)))
            .ToArray();
        LayerInput.DisplayMemberPath = nameof(LayerOption.Label);
        LayerInput.SelectedValuePath = nameof(LayerOption.Position);
        LayerInput.SelectedIndex = selectedPositions.Length > 0 &&
                                   selectedPositions.All(index => index == selectedPositions[0])
            ? selectedPositions[0]
            : -1;
    }

    private void LayerInput_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingProperties || LayerInput.SelectedValue is not int position)
            return;

        MoveSelectedElementsToLayer(position);
    }

    private void MoveSelectedElementsToFront()
    {
        var selected = GetSelectedLayerEntries();
        if (selected.Count > 0)
            MoveLayerEntries(selected, int.MaxValue);
    }

    private void MoveSelectedElementsToBack()
    {
        var selected = GetSelectedLayerEntries();
        if (selected.Count > 0)
            MoveLayerEntries(selected, 0);
    }

    private int GetFrontLayerOrder()
    {
        var maximum = GetLayerEntries().Select(entry => entry.LayerOrder).DefaultIfEmpty(-1).Max();
        if (maximum >= int.MaxValue / 2)
        {
            NormalizeLayerOrders();
            return GetLayerEntries().Count;
        }

        return maximum + 1;
    }

    private void NormalizeLayerOrders()
    {
        var entries = GetLayerEntries();
        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index];
            if (entry.IsEdge)
                _document.Edges.First(edge => edge.Id == entry.Id).LayerOrder = index;
            else
                _document.Nodes.First(node => node.Id == entry.Id).LayerOrder = index;
        }
    }

    private void MoveSelectedElementsToLayer(int position)
    {
        var selected = GetSelectedLayerEntries();
        if (selected.Count > 0)
            MoveLayerEntries(selected, position);
    }

    private void MoveLayerEntries(IReadOnlyCollection<LayerEntry> moving, int targetPosition)
    {
        var movingIds = moving.Select(entry => (entry.IsEdge, entry.Id)).ToHashSet();
        var ordered = GetLayerEntries();
        var movedEntries = ordered
            .Where(entry => movingIds.Contains((entry.IsEdge, entry.Id)))
            .ToList();
        var remaining = ordered
            .Where(entry => !movingIds.Contains((entry.IsEdge, entry.Id)))
            .ToList();
        var insertionIndex = targetPosition == int.MaxValue
            ? remaining.Count
            : Math.Clamp(targetPosition, 0, remaining.Count);
        remaining.InsertRange(insertionIndex, movedEntries);

        if (ordered.Select(entry => (entry.IsEdge, entry.Id))
            .SequenceEqual(remaining.Select(entry => (entry.IsEdge, entry.Id))))
            return;

        for (var index = 0; index < remaining.Count; index++)
        {
            var entry = remaining[index];
            if (entry.IsEdge)
                _document.Edges.First(edge => edge.Id == entry.Id).LayerOrder = index;
            else
                _document.Nodes.First(node => node.Id == entry.Id).LayerOrder = index;
        }

        ApplyLayerZIndices();
        MarkDirty();
        UpdateSelection();
        StatusText.Text = "Ordre des plans modifié";
    }

    private List<LayerEntry> GetSelectedLayerEntries()
    {
        var nodeIds = _selectedNodeIds;
        var edgeId = _selectedEdge?.Id;
        return GetLayerEntries()
            .Where(entry => entry.IsEdge
                ? edgeId == entry.Id
                : nodeIds.Contains(entry.Id))
            .ToList();
    }

    private List<LayerEntry> GetLayerEntries()
    {
        var entries = _document.Edges
            .Select((edge, index) => new LayerEntry(edge.Id, true, edge.LayerOrder, 0, index))
            .Concat(_document.Nodes.Select((node, index) =>
                new LayerEntry(node.Id, false, node.LayerOrder, 1, index)))
            .OrderBy(entry => entry.LayerOrder)
            .ThenBy(entry => entry.KindOrder)
            .ThenBy(entry => entry.DocumentOrder)
            .ToList();
        return entries;
    }

    private static string GetLayerPlanLabel(int position, int count)
    {
        if (count == 1)
            return "Plan unique";
        if (position == 0)
            return "Arrière-plan";
        if (position == count - 1)
            return "Premier plan";
        return $"Plan {position + 1}";
    }

    private void ApplyLayerZIndices()
    {
        foreach (var node in _document.Nodes)
        {
            if (_nodeElements.TryGetValue(node.Id, out var element))
                Panel.SetZIndex(element, GetNodeLayerZIndex(node));
        }

        foreach (var edge in _document.Edges)
            ApplyEdgeLayerZIndex(edge);
    }

    private void ApplyEdgeLayerZIndex(DiagramEdge edge)
    {
        var zIndex = GetEdgeLayerZIndex(edge);
        if (_edgeElements.TryGetValue(edge.Id, out var path))
            Panel.SetZIndex(path, zIndex);
        if (_edgeLabelElements.TryGetValue(edge.Id, out var label))
            Panel.SetZIndex(label, zIndex);
        if (_edgeArrowheads.TryGetValue(edge.Id, out var arrows))
        {
            Panel.SetZIndex(arrows.Start, zIndex);
            foreach (var arrow in arrows.Ends)
                Panel.SetZIndex(arrow, zIndex);
        }
    }

    private static int GetNodeLayerZIndex(DiagramNode node) =>
        ClampLayerZIndex((long)node.LayerOrder * 2 + 1);

    private static int GetEdgeLayerZIndex(DiagramEdge edge) =>
        ClampLayerZIndex((long)edge.LayerOrder * 2);

    private static int ClampLayerZIndex(long value) =>
        (int)Math.Clamp(value, (long)int.MinValue, (long)int.MaxValue - 10);

    private sealed record LayerEntry(
        Guid Id, bool IsEdge, int LayerOrder, int KindOrder, int DocumentOrder);

    private sealed record LayerOption(int Position, string Label);
}
