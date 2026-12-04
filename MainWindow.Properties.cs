using ArchiViewer.Fillings;
using ArchiViewer.Shapes;
using Models.Shapes;
using System.Windows;
using System.Windows.Controls;

namespace ArchiViewer;

public partial class MainWindow
{
    private void Properties_Changed(object sender, RoutedEventArgs e)
    {
        if (_updatingProperties || _selectedNode is null || _selectedNodeIds.Count != 1) return;
        var previousShape = _selectedNode.Shape;
        _selectedNode.Title = TitleInput.Text;
        if (ShapeInput.SelectedItem is ComboBoxItem shapeItem &&
            Enum.TryParse<DiagramShapeKind>(shapeItem.Tag?.ToString(), out var shape))
        {
            _selectedNode.Shape = shape;
            if (previousShape == DiagramShapeKind.Text && shape != DiagramShapeKind.Text)
                _selectedNode.Height = 100;
        }
        if (ReferenceEquals(sender, TextAlignmentInput) &&
            TextAlignmentInput.SelectedItem is ComboBoxItem alignmentItem &&
            Enum.TryParse<DiagramTextAlignment>(alignmentItem.Tag?.ToString(), out var textAlignment))
            _selectedNode.TextAlignment = textAlignment;
        if (FillInput.SelectedItem is FillingStyle filling) _selectedNode.Filling = filling;
        _selectedNode.BorderStyle = GetSelectedEnum(BorderStyleInput, _selectedNode.BorderStyle);
        _selectedNode.BorderThickness = (int)Math.Round(ThicknessInput.Value);
        if (_selectedNode.Shape == DiagramShapeKind.Text)
            UpdateTextNodeHeight(_selectedNode);
        MarkDirty(coalesceTextInput: ReferenceEquals(sender, TitleInput));
        if (ReferenceEquals(sender, TitleInput) &&
            _selectedNode.Shape != DiagramShapeKind.Text &&
            _nodeElements.TryGetValue(_selectedNode.Id, out var element) &&
            element is Grid grid &&
            grid.Children[grid.Children.Count - 1] is Border { Child: TextBlock title } titleSurface)
        {
            title.Text = _selectedNode.Title;
            title.Foreground = GetNodeLabelBrush(_selectedNode);
            titleSurface.Background = GetNodeLabelSurfaceBrush(_selectedNode);
            return;
        }

        UpdateNodeControls([_selectedNode]);
        if (ReferenceEquals(sender, ShapeInput))
            UpdateSelection();
    }

    private void EdgeProperties_Changed(object sender, RoutedEventArgs e)
    {
        if (_updatingProperties || _selectedEdge is not { } edge) return;

        var sourceId = EdgeSourceInput.SelectedValue is Guid selectedSource ? selectedSource : edge.SourceId;
        var targetIds = edge.GetTargetIds().ToList();
        if (!edge.HasMultipleTargets && EdgeTargetInput.SelectedValue is Guid selectedTarget)
            targetIds = [selectedTarget];
        if (targetIds.Contains(sourceId) &&
            (sourceId != edge.SourceId || !targetIds.SequenceEqual(edge.GetTargetIds())))
        {
            _updatingProperties = true;
            EdgeSourceInput.SelectedValue = edge.SourceId;
            if (!edge.HasMultipleTargets)
                EdgeTargetInput.SelectedValue = edge.TargetId;
            _updatingProperties = false;
            StatusText.Text = "Un lien doit relier deux formes distinctes";
            return;
        }

        if (sourceId != edge.SourceId || !targetIds.SequenceEqual(edge.GetTargetIds()))
            SetEdgeEndpoints(edge, sourceId, targetIds);

        edge.Label = EdgeLabelInput.Text;
        edge.Direction = GetSelectedEnum(EdgeDirectionInput, edge.Direction);
        edge.Routing = GetSelectedEnum(EdgeRoutingInput, edge.Routing);
        edge.StrokeStyle = GetSelectedEnum(EdgeStrokeStyleInput, edge.StrokeStyle);
        if (EdgeManhattanBendInput.SelectedItem is ComboBoxItem bendItem &&
            int.TryParse(bendItem.Tag?.ToString(), out var bendCount) &&
            edge.ManhattanBendCount != bendCount)
        {
            edge.ManhattanBendCount = bendCount;
            edge.ManhattanPointOffsetX = null;
            edge.ManhattanPointOffsetY = null;
        }

        UpdateEdgeControl(edge);
        UpdateEdgeSelection();
        EdgeSplineHint.Visibility = edge.Routing == EdgeRouting.Spline
            && !edge.HasMultipleTargets
            ? Visibility.Visible
            : Visibility.Collapsed;
        ResetSplineButton.Visibility = edge.Routing == EdgeRouting.Spline && !edge.HasMultipleTargets
            ? Visibility.Visible
            : Visibility.Collapsed;
        ResetSplineButton.IsEnabled = edge.Routing == EdgeRouting.Spline && !edge.HasMultipleTargets;
        EdgeManhattanHint.Visibility = edge.Routing == EdgeRouting.Manhattan
            && !edge.HasMultipleTargets
            ? Visibility.Visible
            : Visibility.Collapsed;
        ResetManhattanPointButton.Visibility = edge.Routing == EdgeRouting.Manhattan && !edge.HasMultipleTargets
            ? Visibility.Visible
            : Visibility.Collapsed;
        ResetManhattanPointButton.IsEnabled = edge.Routing == EdgeRouting.Manhattan && !edge.HasMultipleTargets;
        EdgeManhattanBendInput.Visibility = edge.Routing == EdgeRouting.Manhattan && !edge.HasMultipleTargets
            ? Visibility.Visible
            : Visibility.Collapsed;
        EdgeManhattanBendInput.SelectedIndex = edge.ManhattanBendCount - 1;
        MarkDirty(coalesceTextInput: ReferenceEquals(sender, EdgeLabelInput));
    }

    private void SetEdgeEndpoints(DiagramEdge edge, Guid sourceId, IReadOnlyList<Guid> targetIds)
    {
        if (_edgesByNodeId.TryGetValue(edge.SourceId, out var oldSourceEdges))
            oldSourceEdges.Remove(edge);
        foreach (var oldTargetId in edge.GetTargetIds())
        {
            if (_edgesByNodeId.TryGetValue(oldTargetId, out var oldTargetEdges))
                oldTargetEdges.Remove(edge);
        }

        edge.SourceId = sourceId;
        edge.TargetId = targetIds[0];
        edge.AdditionalTargetIds = targetIds.Count > 1 ? targetIds.Skip(1).ToList() : null;
        _edgesByNodeId[sourceId].Add(edge);
        foreach (var targetId in targetIds)
        {
            if (targetId != sourceId && !_edgesByNodeId[targetId].Contains(edge))
                _edgesByNodeId[targetId].Add(edge);
        }
    }

    private void ResetSplineControls_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedEdge is not { } edge) return;
        edge.Control1OffsetX = null;
        edge.Control1OffsetY = null;
        edge.Control2OffsetX = null;
        edge.Control2OffsetY = null;
        edge.SplinePointOffsetX = null;
        edge.SplinePointOffsetY = null;
        UpdateEdgeControl(edge);
        MarkDirty();
        StatusText.Text = "Point milieu de la spline réinitialisé";
    }

    private void ResetManhattanPoint_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedEdge is not { Routing: EdgeRouting.Manhattan } edge) return;
        edge.ManhattanPointOffsetX = null;
        edge.ManhattanPointOffsetY = null;
        edge.ManhattanBendCount = 1;
        _updatingProperties = true;
        EdgeManhattanBendInput.SelectedIndex = 0;
        _updatingProperties = false;
        UpdateEdgeControl(edge);
        MarkDirty();
        StatusText.Text = "Tracé Manhattan réinitialisé";
    }

    private void GroupProperties_Changed(object sender, RoutedEventArgs e)
    {
        if (_updatingProperties) return;
        var selectedNodes = GetSelectedNodes();
        if (selectedNodes.Count < 2 ||
            selectedNodes[0].GroupId is not Guid groupId ||
            selectedNodes.Any(node => node.GroupId != groupId))
            return;

        foreach (var node in selectedNodes)
        {
            if (ReferenceEquals(sender, GroupFillInput) && GroupFillInput.SelectedItem is FillingStyle filling)
                node.Filling = filling;
            if (ReferenceEquals(sender, GroupBorderStyleInput))
                node.BorderStyle = GetSelectedEnum(GroupBorderStyleInput, node.BorderStyle);
        }

        MarkDirty();
        UpdateNodeControls(selectedNodes);
    }
    private void ThicknessInput_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        Properties_Changed(sender, e);
    }
}
