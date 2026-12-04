using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ArchiViewer;

public partial class MainWindow
{
    private void Group_Click(object sender, RoutedEventArgs e)
    {
        var selectedNodes = GetSelectedNodes();
        if (selectedNodes.Count < 2) return;

        var groupId = Guid.NewGuid();
        foreach (var node in selectedNodes)
            node.GroupId = groupId;

        MarkDirty();
        UpdateSelection();
        StatusText.Text = "Formes groupées — elles se déplacent ensemble";
    }

    private void Ungroup_Click(object sender, RoutedEventArgs e)
    {
        var groupIds = GetSelectedNodes()
            .Where(node => node.GroupId is not null)
            .Select(node => node.GroupId!.Value)
            .ToHashSet();
        if (groupIds.Count == 0) return;

        foreach (var node in _document.Nodes.Where(node => node.GroupId is Guid id && groupIds.Contains(id)))
            node.GroupId = null;

        MarkDirty();
        UpdateSelection();
        StatusText.Text = "Groupes dissociés";
    }

    private void Canvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource != DiagramCanvas) return;

        if (_selectedEdge is not null)
        {
            _selectedEdge = null;
            UpdateEdgeSelection();
        }

        if (_connectionMode)
        {
            _connectionMode = false;
            _connectionSource = null;
            UpdateInteractionModeVisuals();
            ConnectButton.Background = GetThemeBrush("ThemeSidebarButtonResetBrush");
            StatusText.Text = "Création du lien annulée";
            e.Handled = true;
            return;
        }

        _marqueeStart = e.GetPosition(DiagramCanvas);
        _isMarqueeSelecting = true;
        var accentColor = GetAccentColor();
        _marqueeRectangle = new Rectangle
        {
            Fill = new SolidColorBrush(Color.FromArgb(35, accentColor.R, accentColor.G, accentColor.B)),
            Stroke = GetAccentBrush(),
            StrokeThickness = 1,
            StrokeDashArray = new DoubleCollection { 3, 2 },
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed
        };
        Panel.SetZIndex(_marqueeRectangle, int.MaxValue - 1);
        DiagramCanvas.Children.Add(_marqueeRectangle);
        DiagramCanvas.CaptureMouse();
        e.Handled = true;
    }

    private void Canvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isMarqueeSelecting || _marqueeRectangle is null || e.LeftButton != MouseButtonState.Pressed)
            return;

        var current = e.GetPosition(DiagramCanvas);
        var left = Math.Min(_marqueeStart.X, current.X);
        var top = Math.Min(_marqueeStart.Y, current.Y);
        var width = Math.Abs(current.X - _marqueeStart.X);
        var height = Math.Abs(current.Y - _marqueeStart.Y);
        Canvas.SetLeft(_marqueeRectangle, left);
        Canvas.SetTop(_marqueeRectangle, top);
        _marqueeRectangle.Width = width;
        _marqueeRectangle.Height = height;
        _marqueeRectangle.Visibility = width > 3 || height > 3 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Canvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isMarqueeSelecting) return;

        var current = e.GetPosition(DiagramCanvas);
        var selectionBounds = new Rect(_marqueeStart, current);
        var didMarqueeSelect = selectionBounds.Width > 3 || selectionBounds.Height > 3;
        _isMarqueeSelecting = false;
        DiagramCanvas.ReleaseMouseCapture();
        if (_marqueeRectangle is not null)
            DiagramCanvas.Children.Remove(_marqueeRectangle);
        _marqueeRectangle = null;

        if (!didMarqueeSelect)
        {
            SelectNode(null);
            return;
        }

        var previousSelection = _selectedNodeIds.ToArray();
        var hitNodes = _document.Nodes
            .Where(node => selectionBounds.IntersectsWith(new Rect(node.X, node.Y, node.Width, node.Height)))
            .ToList();
        var selectedNodes = hitNodes
            .SelectMany(GetGroupMembers)
            .DistinctBy(node => node.Id)
            .ToList();
        _selectedNodeIds.Clear();
        foreach (var node in selectedNodes)
            _selectedNodeIds.Add(node.Id);
        _selectedNode = hitNodes.LastOrDefault() ?? selectedNodes.LastOrDefault();
        UpdateSelection();
        RefreshSelectionVisuals(previousSelection.Concat(_selectedNodeIds).Distinct());
        if (selectedNodes.Count > 1)
            StatusText.Text = $"{selectedNodes.Count} formes sélectionnées";
        else if (selectedNodes.Count == 1)
            StatusText.Text = "1 forme sélectionnée";
        else
            StatusText.Text = "Aucune forme dans la sélection";
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var selectedIds = _selectedNodeIds.ToHashSet();
        if (selectedIds.Count == 0)
        {
            if (_selectedEdge is not { } edge) return;
            _document.Edges.Remove(edge);
            RemoveEdgeControl(edge);
            MarkDirty();
            UpdateSelection();
            StatusText.Text = "Lien supprimé";
            return;
        }

        var affectedEdges = _document.Edges
            .Where(edge => selectedIds.Contains(edge.SourceId) ||
                           edge.GetTargetIds().Any(selectedIds.Contains))
            .ToArray();
        foreach (var edge in affectedEdges)
        {
            if (selectedIds.Contains(edge.SourceId))
            {
                _document.Edges.Remove(edge);
                RemoveEdgeControl(edge);
                continue;
            }

            var remainingTargets = edge.GetTargetIds()
                .Where(targetId => !selectedIds.Contains(targetId))
                .ToList();
            if (remainingTargets.Count == 0)
            {
                _document.Edges.Remove(edge);
                RemoveEdgeControl(edge);
                continue;
            }

            SetEdgeEndpoints(edge, edge.SourceId, remainingTargets);
            UpdateEdgeControl(edge);
        }

        foreach (var id in selectedIds)
        {
            if (_nodeElements.Remove(id, out var element))
                DiagramCanvas.Children.Remove(element);
            _nodesById.Remove(id);
            _edgesByNodeId.Remove(id);
            _decodedImageCache.Remove(id);
        }
        _document.Nodes.RemoveAll(node => selectedIds.Contains(node.Id));
        _selectedNodeIds.Clear();
        _selectedNode = null;
        MarkDirty();
        UpdateSelection();
        RefreshSelectionVisuals(selectedIds);
        StatusText.Text = "Forme supprimée";
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var controlPressed = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        if (controlPressed && (e.Key == Key.Z || e.Key == Key.Y))
        {
            if (_editingTitleInput is not null)
                FinishTitleEdit(commit: true);

            if (e.Key == Key.Y || (Keyboard.Modifiers & ModifierKeys.Shift) != 0)
                Redo();
            else
                Undo();
            e.Handled = true;
            return;
        }

        if (e.Key != Key.Delete ||
            Keyboard.FocusedElement is TextBoxBase ||
            Keyboard.FocusedElement is ComboBox ||
            (_selectedNodeIds.Count == 0 && _selectedEdge is null))
        {
            return;
        }

        Delete_Click(this, new RoutedEventArgs());
        e.Handled = true;
    }
}
