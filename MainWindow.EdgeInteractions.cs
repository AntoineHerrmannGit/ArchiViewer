using ArchiViewer.Fillings;
using ArchiViewer.Shapes;
using Models.Shapes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Shapes;
using PathShape = System.Windows.Shapes.Path;

namespace ArchiViewer;

public partial class MainWindow
{
    private void Edge_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is PathShape { Tag: DiagramEdge edge })
        {
            _selectedEdge = edge;
            SelectNode(null);
            UpdateEdgeSelection();
            StatusText.Text = "Lien sélectionné — modifiez ses propriétés dans la colonne de droite";
            e.Handled = true;
        }
    }

    private void Edge_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not PathShape { Tag: DiagramEdge edge } path) return;
        _selectedEdge = edge;
        SelectNode(null);
        UpdateEdgeSelection();
        var menu = CreateEdgeContextMenu(edge);
        menu.PlacementTarget = path;
        menu.Placement = PlacementMode.MousePoint;
        e.Handled = true;
        menu.IsOpen = true;
    }

    private void EdgeLabel_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not TextBlock { Tag: DiagramEdge edge } label)
            return;

        _selectedEdge = edge;
        SelectNode(null);
        _draggedEdgeLabel = edge;
        _draggedEdgeLabelElement = label;
        _edgeLabelDragStart = e.GetPosition(DiagramCanvas);
        _edgeLabelStartAlong = edge.LabelOffsetAlong;
        _edgeLabelStartPerpendicular = edge.LabelOffsetPerpendicular;
        _edgeLabelMoved = false;
        label.CaptureMouse();
        UpdateEdgeSelection();
        e.Handled = true;
    }

    private void EdgeLabel_MouseMove(object sender, MouseEventArgs e)
    {
        if (_draggedEdgeLabel is not { } edge ||
            _draggedEdgeLabelElement is null ||
            e.LeftButton != MouseButtonState.Pressed ||
            !_nodesById.TryGetValue(edge.SourceId, out var source))
            return;

        var targets = GetEdgeTargets(edge);
        if (targets.Count == 0)
            return;

        var (_, tangent) = GetEdgeLabelAnchor(edge, source, targets);
        var perpendicular = new Vector(-tangent.Y, tangent.X);
        var delta = e.GetPosition(DiagramCanvas) - _edgeLabelDragStart;
        var along = Math.Clamp(
            _edgeLabelStartAlong + Vector.Multiply(delta, tangent),
            -DiagramEdge.MaximumLabelAlongOffset,
            DiagramEdge.MaximumLabelAlongOffset);
        var offsetPerpendicular = Math.Clamp(
            _edgeLabelStartPerpendicular + Vector.Multiply(delta, perpendicular),
            -DiagramEdge.MaximumLabelPerpendicularOffset,
            DiagramEdge.MaximumLabelPerpendicularOffset);

        if (along != edge.LabelOffsetAlong || offsetPerpendicular != edge.LabelOffsetPerpendicular)
        {
            edge.LabelOffsetAlong = along;
            edge.LabelOffsetPerpendicular = offsetPerpendicular;
            _edgeLabelMoved = true;
            UpdateEdgeControl(edge);
        }

        e.Handled = true;
    }

    private void EdgeLabel_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _draggedEdgeLabelElement?.ReleaseMouseCapture();
        if (_edgeLabelMoved)
        {
            MarkDirty();
            StatusText.Text = "Position du libellé de lien modifiée";
        }

        _draggedEdgeLabel = null;
        _draggedEdgeLabelElement = null;
        _edgeLabelMoved = false;
        e.Handled = true;
    }

    private ContextMenu CreateEdgeContextMenu(DiagramEdge edge)
    {
        var menu = new ContextMenu();
        menu.Items.Add(CreateEdgeChoiceMenu(
            "Sens",
            Enum.GetValues<EdgeDirection>(),
            edge.Direction,
            value => edge.Direction = value,
            edge));
        menu.Items.Add(CreateEdgeChoiceMenu(
            "Tracé",
            Enum.GetValues<EdgeRouting>(),
            edge.Routing,
            value => edge.Routing = value,
            edge));
        menu.Items.Add(CreateEdgeChoiceMenu(
            "Style du trait",
            Enum.GetValues<LineStyle>(),
            edge.StrokeStyle,
            value => edge.StrokeStyle = value,
            edge));
        var mergeableEdges = GetMergeableOutgoingEdges(edge);
        var mergedTargetCount = mergeableEdges.SelectMany(candidate => candidate.GetTargetIds()).Distinct().Count();
        if (mergeableEdges.Count > 1 && mergedTargetCount > 1)
        {
            var merge = new MenuItem { Header = $"Fusionner les liens sortants ({mergedTargetCount} cibles)" };
            merge.Click += (_, _) => MergeOutgoingEdges(edge, mergeableEdges);
            menu.Items.Add(merge);
        }
        menu.Items.Add(new Separator());
        var bringToFront = new MenuItem { Header = "Passer au premier plan" };
        bringToFront.Click += (_, _) => MoveSelectedElementsToFront();
        menu.Items.Add(bringToFront);
        var sendToBack = new MenuItem { Header = "Passer à l’arrière-plan" };
        sendToBack.Click += (_, _) => MoveSelectedElementsToBack();
        menu.Items.Add(sendToBack);
        menu.Items.Add(new Separator());
        var delete = new MenuItem { Header = "Supprimer le lien" };
        delete.Click += (_, _) =>
        {
            _document.Edges.Remove(edge);
            RemoveEdgeControl(edge);
            MarkDirty();
            UpdateEdgeSelection();
            UpdateSelection();
            StatusText.Text = "Lien supprimé";
        };
        menu.Items.Add(delete);
        return menu;
    }

    private List<DiagramEdge> GetMergeableOutgoingEdges(DiagramEdge selectedEdge)
    {
        var candidates = _document.Edges
            .Where(edge => edge.SourceId == selectedEdge.SourceId &&
                           edge.Direction == selectedEdge.Direction &&
                           edge.Routing == selectedEdge.Routing &&
                           edge.StrokeStyle == selectedEdge.StrokeStyle &&
                           edge.StrokeColor == selectedEdge.StrokeColor &&
                           string.Equals(edge.Label, selectedEdge.Label, StringComparison.Ordinal) &&
                           edge.GetTargetIds().All(targetId => targetId != edge.SourceId))
            .ToList();
        if (!candidates.Contains(selectedEdge))
            return [];

        return [selectedEdge, .. candidates.Where(edge => edge.Id != selectedEdge.Id)];
    }

    private void MergeOutgoingEdges(DiagramEdge selectedEdge, IReadOnlyList<DiagramEdge> edgesToMerge)
    {
        var targetIds = edgesToMerge
            .SelectMany(edge => edge.GetTargetIds())
            .Distinct()
            .ToList();
        if (targetIds.Count < 2)
            return;

        foreach (var oldTargetId in selectedEdge.GetTargetIds())
        {
            if (_edgesByNodeId.TryGetValue(oldTargetId, out var adjacentEdges))
                adjacentEdges.Remove(selectedEdge);
        }

        selectedEdge.TargetId = targetIds[0];
        selectedEdge.AdditionalTargetIds = targetIds.Skip(1).ToList();
        selectedEdge.Control1OffsetX = null;
        selectedEdge.Control1OffsetY = null;
        selectedEdge.Control2OffsetX = null;
        selectedEdge.Control2OffsetY = null;
        selectedEdge.SplinePointOffsetX = null;
        selectedEdge.SplinePointOffsetY = null;
        selectedEdge.ManhattanPointOffsetX = null;
        selectedEdge.ManhattanPointOffsetY = null;
        foreach (var targetId in targetIds)
        {
            if (targetId != selectedEdge.SourceId && !_edgesByNodeId[targetId].Contains(selectedEdge))
                _edgesByNodeId[targetId].Add(selectedEdge);
        }

        foreach (var edge in edgesToMerge.Where(edge => edge.Id != selectedEdge.Id).ToArray())
        {
            _document.Edges.Remove(edge);
            RemoveEdgeControl(edge);
        }

        UpdateEdgeControl(selectedEdge);
        UpdateEdgeSelection();
        UpdateSelection();
        MarkDirty();
        StatusText.Text = $"Liens fusionnés en une branche commune vers {targetIds.Count} cibles";
    }

    private MenuItem CreateEdgeChoiceMenu<T>(
        string header, IEnumerable<T> options, T current, Action<T> setValue, DiagramEdge edge) where T : struct, Enum
    {
        var parent = new MenuItem { Header = header };
        foreach (var option in options)
        {
            var item = new MenuItem
            {
                Header = GetEdgeOptionLabel(option),
                IsCheckable = true,
                IsChecked = EqualityComparer<T>.Default.Equals(current, option)
            };
            item.Click += (_, _) =>
            {
                setValue(option);
                UpdateEdgeControl(edge);
                MarkDirty();
                UpdateEdgeSelection();
                UpdateSelection();
                StatusText.Text = $"{header} : {GetEdgeOptionLabel(option)}";
            };
            parent.Items.Add(item);
        }
        return parent;
    }

    private static string GetEdgeOptionLabel(object option) => option switch
    {
        EdgeDirection.None => "Trait simple",
        EdgeDirection.Forward => "Flèche",
        EdgeDirection.Both => "Double flèche",
        EdgeRouting.Straight => "Ligne droite",
        EdgeRouting.Manhattan => "Manhattan",
        EdgeRouting.Spline => "Courbe spline",
        _ => option.ToString() ?? string.Empty
    };

    private void EdgeControl_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Ellipse { Tag: EdgeControlHandle handle }) return;
        _selectedEdge = handle.Edge;
        _draggedControlHandle = handle;
        _draggedControlElement = (Ellipse)sender;
        _controlDragStart = e.GetPosition(DiagramCanvas);
        _controlPointMoved = false;
        _draggedControlElement.CaptureMouse();
        UpdateEdgeSelection();
        e.Handled = true;
    }

    private void EdgeControl_MouseMove(object sender, MouseEventArgs e)
    {
        if (_draggedControlHandle is not { } handle ||
            _draggedControlElement is null || e.LeftButton != MouseButtonState.Pressed)
            return;

        var point = e.GetPosition(DiagramCanvas);
        _controlPointMoved |= point != _controlDragStart;
        if (!_nodesById.TryGetValue(handle.Edge.SourceId, out var source) ||
            !_nodesById.TryGetValue(handle.Edge.TargetId, out var target))
            return;

        var node = handle.Index == 1 ? source : target;
        if (handle.Index == 3)
        {
            handle.Edge.ManhattanBendCount = 2;
            var start = GetConnectionPoint(source, target);
            var end = GetConnectionPoint(target, source);
            if (Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y))
            {
                handle.Edge.ManhattanPointOffsetX = 0;
                handle.Edge.ManhattanPointOffsetY = point.Y - (start.Y + end.Y) / 2;
            }
            else
            {
                handle.Edge.ManhattanPointOffsetX = point.X - (start.X + end.X) / 2;
                handle.Edge.ManhattanPointOffsetY = 0;
            }
        }
        else if (handle.Index == 4)
        {
            var splineStart = GetConnectionPoint(source, target);
            var splineEnd = GetConnectionPoint(target, source);
            handle.Edge.SplinePointOffsetX = point.X - (splineStart.X + splineEnd.X) / 2;
            handle.Edge.SplinePointOffsetY = point.Y - (splineStart.Y + splineEnd.Y) / 2;
            handle.Edge.Control1OffsetX = null;
            handle.Edge.Control1OffsetY = null;
            handle.Edge.Control2OffsetX = null;
            handle.Edge.Control2OffsetY = null;
        }
        else
        {
            var offsetX = point.X - (node.X + node.Width / 2);
            var offsetY = point.Y - (node.Y + node.Height / 2);
            if (handle.Index == 1)
            {
                handle.Edge.Control1OffsetX = offsetX;
                handle.Edge.Control1OffsetY = offsetY;
            }
            else
            {
                handle.Edge.Control2OffsetX = offsetX;
                handle.Edge.Control2OffsetY = offsetY;
            }
        }

        UpdateEdgeControl(handle.Edge);
        e.Handled = true;
    }

    private void EdgeControl_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _draggedControlElement?.ReleaseMouseCapture();
        if (_controlPointMoved)
        {
            if (_draggedControlHandle?.Index == 3)
            {
                _updatingProperties = true;
                EdgeManhattanBendInput.SelectedIndex = _draggedControlHandle.Edge.ManhattanBendCount - 1;
                _updatingProperties = false;
            }
            MarkDirty();
            StatusText.Text = _draggedControlHandle?.Index switch
            {
                3 => "Point milieu Manhattan modifié",
                4 => "Point milieu de la spline modifié",
                _ => "Points de contrôle du lien modifiés"
            };
        }
        _draggedControlHandle = null;
        _draggedControlElement = null;
        _controlPointMoved = false;
        e.Handled = true;
    }
}
