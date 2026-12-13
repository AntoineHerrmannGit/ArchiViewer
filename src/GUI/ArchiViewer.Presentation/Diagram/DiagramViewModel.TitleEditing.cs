namespace ArchiViewer.Presentation.Diagram;

public sealed partial class DiagramViewModel
{
    // ----- Édition du titre sur place -----

    public NodeViewModel? EditingNode => _editingNode;

    public void BeginTitleEdit(Guid nodeId) => BeginTextEdit(nodeId, body: false);

    /// <summary>Édition sur place de la zone de texte d’une note (sans effet pour une autre forme).</summary>
    public void BeginBodyEdit(Guid nodeId)
    {
        if (Editor.Index.TryGetNode(nodeId, out var node) && node.IsNote)
            BeginTextEdit(nodeId, body: true);
    }

    private void BeginTextEdit(Guid nodeId, bool body)
    {
        if (_editingNode is not null || !_nodes.TryGetValue(nodeId, out var node))
            return;

        _editingNode = node;
        _editingBody = body;
        _editingOriginalTitle = body ? node.Body : node.Title;
        node.SetEditingTextSilently(_editingOriginalTitle);
        if (body)
            node.IsEditingBody = true;
        else
            node.IsEditingTitle = true;
        OnPropertyChanged(nameof(EditingNode));
    }

    /// <summary>
    /// Termine l’édition sur place (titre, ou zone de texte d’une note) : Entrée (Ctrl+Entrée pour la zone de texte)
    /// ou perte du focus valident, Échap annule.
    /// </summary>
    public void FinishTitleEdit(bool commit)
    {
        if (_editingNode is not { } node)
            return;

        var text = commit ? node.EditingText : _editingOriginalTitle;
        var original = _editingOriginalTitle;
        var body = _editingBody;
        StopTextEdit(node);
        if (body)
            Editor.PreviewNodeBody(node.Id, text);
        else
            Editor.PreviewNodeTitle(node.Id, text);
        if (text != original)
        {
            Editor.Commit();
            AfterEdit();
        }
    }

    private void CancelTitleEditWithoutHistory()
    {
        if (_editingNode is { } node)
            StopTextEdit(node);
    }

    private void StopTextEdit(NodeViewModel node)
    {
        _editingNode = null;
        _editingBody = false;
        node.IsEditingTitle = false;
        node.IsEditingBody = false;
        OnPropertyChanged(nameof(EditingNode));
    }

    private void OnTitleEdited(NodeViewModel node, string text)
    {
        if (!ReferenceEquals(_editingNode, node))
            return;
        if (_editingBody)
            Editor.PreviewNodeBody(node.Id, text);
        else
            Editor.PreviewNodeTitle(node.Id, text);
    }
}
