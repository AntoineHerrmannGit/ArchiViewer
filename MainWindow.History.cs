using Models;
using System.Windows;

namespace ArchiViewer;

public partial class MainWindow
{
    private void Undo_Click(object sender, RoutedEventArgs e) => Undo();

    private void Redo_Click(object sender, RoutedEventArgs e) => Redo();

    private void Undo()
    {
        if (!_history.TryUndo(out var snapshot))
            return;

        RestoreHistorySnapshot(snapshot, "Annulation effectuée");
    }

    private void Redo()
    {
        if (!_history.TryRedo(out var snapshot))
            return;

        RestoreHistorySnapshot(snapshot, "Action rétablie");
    }

    private void RestoreHistorySnapshot(string snapshot, string status)
    {
        var restoredDocument = DiagramSerializer.Deserialize(snapshot);
        var selectedNodeIds = _selectedNodeIds.ToHashSet();
        var selectedNodeId = _selectedNode?.Id;
        var selectedEdgeId = _selectedEdge?.Id;

        _textEditHistoryTimer.Stop();
        _isRestoringHistory = true;
        try
        {
            _document = restoredDocument;
            _decodedImageCache.Clear();
            _selectedNodeIds.Clear();
            foreach (var node in _document.Nodes.Where(node => selectedNodeIds.Contains(node.Id)))
                _selectedNodeIds.Add(node.Id);
            _selectedNode = _document.Nodes.FirstOrDefault(node => node.Id == selectedNodeId)
                ?? _document.Nodes.FirstOrDefault(node => _selectedNodeIds.Contains(node.Id));
            _selectedEdge = null;
            _connectionMode = false;
            _connectionSource = null;
            _draggedElement?.ReleaseMouseCapture();
            _draggedElement = null;
            _dragStartPositions.Clear();
            _draggedEdgeLabelElement?.ReleaseMouseCapture();
            _draggedEdgeLabel = null;
            _draggedEdgeLabelElement = null;
            _draggedControlElement?.ReleaseMouseCapture();
            _draggedControlHandle = null;
            _draggedControlElement = null;
            UpdateDocumentTitle();

            RenderDocument();
            _selectedEdge = _document.Edges.FirstOrDefault(edge => edge.Id == selectedEdgeId);
            if (_selectedEdge is not null)
            {
                _selectedNode = null;
                _selectedNodeIds.Clear();
            }
            UpdateSelection();
            RefreshSelectionVisuals();
            if (_selectedEdge is not null)
                UpdateEdgeSelection();

            UpdateHistoryCommands();
            StatusText.Text = _history.IsDirty ? status : "Version enregistrée restaurée";
        }
        finally
        {
            _isRestoringHistory = false;
        }
    }

    private void ResetHistory()
    {
        _textEditHistoryTimer.Stop();
        _history.Reset(DiagramSerializer.Serialize(_document));
        UpdateHistoryCommands();
    }

    private void UpdateHistoryCommands()
    {
        UndoMenuItem.IsEnabled = _history.CanUndo;
        RedoMenuItem.IsEnabled = _history.CanRedo;
    }
    private void MarkDirty(bool coalesceTextInput = false)
    {
        if (_isRestoringHistory)
            return;

        var snapshot = DiagramSerializer.Serialize(_document);
        _history.Record(snapshot, coalesceTextInput);

        if (coalesceTextInput)
        {
            _textEditHistoryTimer.Stop();
            _textEditHistoryTimer.Start();
        }
        else
        {
            _textEditHistoryTimer.Stop();
            _history.EndTextInputCoalescing();
        }

        StatusText.Text = _history.IsDirty ? "Modifications non enregistrées" : "Version enregistrée restaurée";
        UpdateHistoryCommands();
    }
}
