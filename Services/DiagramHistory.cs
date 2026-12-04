namespace ArchiViewer.Services;

internal sealed class DiagramHistory
{
    private const int MaximumHistoryEntries = 100;
    private readonly List<string> _undo = [];
    private readonly List<string> _redo = [];
    private string _currentSnapshot = string.Empty;
    private string _savedSnapshot = string.Empty;
    private bool _isCoalescingTextInput;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public bool IsDirty => !string.Equals(_currentSnapshot, _savedSnapshot, StringComparison.Ordinal);

    public void Reset(string snapshot)
    {
        _undo.Clear();
        _redo.Clear();
        _currentSnapshot = snapshot;
        _savedSnapshot = snapshot;
        _isCoalescingTextInput = false;
    }

    public void Record(string snapshot, bool coalesceTextInput)
    {
        if (!string.Equals(snapshot, _currentSnapshot, StringComparison.Ordinal))
        {
            if (!coalesceTextInput || !_isCoalescingTextInput)
            {
                AddEntry(_undo, _currentSnapshot);
                _redo.Clear();
            }
            _currentSnapshot = snapshot;
        }

        _isCoalescingTextInput = coalesceTextInput;
    }

    public bool TryUndo(out string snapshot)
    {
        if (!CanUndo)
        {
            snapshot = string.Empty;
            return false;
        }

        snapshot = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        AddEntry(_redo, _currentSnapshot);
        _currentSnapshot = snapshot;
        _isCoalescingTextInput = false;
        return true;
    }

    public bool TryRedo(out string snapshot)
    {
        if (!CanRedo)
        {
            snapshot = string.Empty;
            return false;
        }

        snapshot = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        AddEntry(_undo, _currentSnapshot);
        _currentSnapshot = snapshot;
        _isCoalescingTextInput = false;
        return true;
    }

    public void MarkSaved(string snapshot)
    {
        _currentSnapshot = snapshot;
        _savedSnapshot = snapshot;
        _isCoalescingTextInput = false;
    }

    public void EndTextInputCoalescing() => _isCoalescingTextInput = false;

    private static void AddEntry(List<string> history, string snapshot)
    {
        history.Add(snapshot);
        if (history.Count > MaximumHistoryEntries)
            history.RemoveAt(0);
    }
}
