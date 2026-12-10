using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Editing.History;

/// <summary>
/// Historique annuler/rétablir par instantanés : copies en mémoire du document (images partagées),
/// 100 entrées au plus de chaque côté, fusion des saisies de texte consécutives.
/// Les instantanés stockés ne sont jamais modifiés, sauf par <see cref="Translate"/>.
/// </summary>
public sealed class DiagramHistory
{
    public const int MaximumEntries = 100;

    private readonly List<DiagramDocument> _undo = [];
    private readonly List<DiagramDocument> _redo = [];
    private DiagramDocument _current = new();
    private DiagramDocument _saved = new();
    private bool _isCoalescingTextInput;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Vrai si le dernier état enregistré dans l’historique diffère de la version enregistrée.</summary>
    public bool IsDirty => !DiagramDocumentComparer.AreEqual(_current, _saved);

    public int UndoCount => _undo.Count;
    public int RedoCount => _redo.Count;

    /// <summary>Repart de zéro : le document devient la version enregistrée.</summary>
    public void Reset(DiagramDocument document)
    {
        _undo.Clear();
        _redo.Clear();
        _current = document.Clone();
        _saved = _current;
        _isCoalescingTextInput = false;
    }

    /// <summary>
    /// Enregistre l’état du document s’il a changé. Une saisie de texte (<paramref name="coalesceTextInput"/>)
    /// qui suit une autre saisie de texte ne crée pas de nouvelle entrée.
    /// </summary>
    /// <returns>Vrai si le document avait changé.</returns>
    public bool Record(DiagramDocument document, bool coalesceTextInput)
    {
        var changed = !DiagramDocumentComparer.AreEqual(document, _current);
        if (changed)
        {
            if (!coalesceTextInput || !_isCoalescingTextInput)
            {
                AddEntry(_undo, _current);
                _redo.Clear();
            }
            _current = document.Clone();
        }

        _isCoalescingTextInput = coalesceTextInput;
        return changed;
    }

    /// <summary>État précédent (copie modifiable), ou null s’il n’y en a pas.</summary>
    public DiagramDocument? Undo() => Move(_undo, _redo);

    /// <summary>État suivant (copie modifiable), ou null s’il n’y en a pas.</summary>
    public DiagramDocument? Redo() => Move(_redo, _undo);

    /// <summary>Plus aucune version n’est enregistrée : un document non vide est « modifié » (diagramme importé).</summary>
    public void MarkUnsaved()
    {
        _saved = new DiagramDocument();
        _isCoalescingTextInput = false;
    }

    /// <summary>Le document devient la version enregistrée.</summary>
    public void MarkSaved(DiagramDocument document)
    {
        _current = document.Clone();
        _saved = _current;
        _isCoalescingTextInput = false;
    }

    /// <summary>Termine la fusion de la saisie de texte en cours.</summary>
    public void EndTextInputCoalescing() => _isCoalescingTextInput = false;

    /// <summary>
    /// Décale toutes les formes de tous les instantanés. Sert quand le canevas s’étend vers la gauche
    /// ou vers le haut : annuler ne fait alors plus « sauter » le diagramme.
    /// </summary>
    public void Translate(double offsetX, double offsetY)
    {
        if (offsetX == 0 && offsetY == 0)
            return;

        var snapshots = new HashSet<DiagramDocument>(ReferenceEqualityComparer.Instance);
        snapshots.UnionWith(_undo);
        snapshots.UnionWith(_redo);
        snapshots.Add(_current);
        snapshots.Add(_saved);
        foreach (var snapshot in snapshots)
        {
            foreach (var node in snapshot.Nodes)
            {
                node.X += offsetX;
                node.Y += offsetY;
            }
            foreach (var edge in snapshot.Edges)
                edge.Waypoints = edge.Waypoints.Select(point => new DiagramPoint(point.X + offsetX, point.Y + offsetY)).ToList();
        }
    }

    private DiagramDocument? Move(List<DiagramDocument> from, List<DiagramDocument> to)
    {
        if (from.Count == 0)
            return null;

        var snapshot = from[^1];
        from.RemoveAt(from.Count - 1);
        AddEntry(to, _current);
        _current = snapshot;
        _isCoalescingTextInput = false;
        return snapshot.Clone();
    }

    private static void AddEntry(List<DiagramDocument> history, DiagramDocument snapshot)
    {
        history.Add(snapshot);
        if (history.Count > MaximumEntries)
            history.RemoveAt(0);
    }
}
