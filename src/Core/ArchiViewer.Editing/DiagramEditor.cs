using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.Changes;
using ArchiViewer.Editing.History;
using ArchiViewer.Editing.Indexing;
using ArchiViewer.Editing.Layers;
using ArchiViewer.Editing.Text;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Editing;

/// <summary>
/// Détient le document, son index et son historique ; toutes les modifications passent par ici.
/// Chaque opération enregistre une entrée d’historique, sauf les aperçus (<c>Preview…</c>)
/// des interactions en cours, que <see cref="Commit"/> enregistre à la fin du geste.
/// Les invariants du format sont maintenus : coordonnées positives, pas de lien d’une forme vers elle-même,
/// groupes d’au moins deux formes, hauteur des textes mesurée, plans renumérotés après remplacement.
/// </summary>
public sealed partial class DiagramEditor
{
    private readonly IEdgeShapeBuilder _edgeShapes;
    private readonly INodeTextMeasurer _textMeasurer;
    private readonly DiagramHistory _history = new();
    private readonly DiagramIndex _index = new();
    private ChangeSet _pending = new();

    // Déplacement en cours : points de passage des liens au début du geste (voir PreviewMoveNodes).
    private IReadOnlyDictionary<Guid, Point2D>? _moveStarts;
    private Dictionary<Guid, List<DiagramPoint>> _moveWaypoints = [];
    private HashSet<Guid> _moveAutomatic = [];

    // Pendant un glissement, l’ordre des extrémités écartées et les chemins choisis sont figés (sans dénouage ni
    // choix, donc sans saut) ; ils sont libérés à l’enregistrement suivant, et les liens sont alors redessinés.
    private EdgeLayoutMemory? _frozen;

    // Formes de tous les liens, gardées tant que le document ne change pas (voir Arrangement).
    private (List<EdgeLink> Links, EdgeArrangement Result)? _arrangement;

    public DiagramEditor(IEdgeShapeBuilder edgeShapes, INodeTextMeasurer textMeasurer)
    {
        _edgeShapes = edgeShapes;
        _textMeasurer = textMeasurer;
        Document = new DiagramDocument();
        _index.Rebuild(Document);
        _history.Reset(Document);
    }

    /// <summary>Après chaque modification du document.</summary>
    public event EventHandler<DiagramChangedEventArgs>? Changed;

    /// <summary>Quand l’état de l’historique (annuler, rétablir, modifié) peut avoir changé.</summary>
    public event EventHandler? HistoryChanged;

    /// <summary>Document courant. À modifier uniquement par les méthodes de l’éditeur.</summary>
    public DiagramDocument Document { get; private set; }

    public DiagramIndex Index => _index;

    public bool CanUndo => _history.CanUndo;
    public bool CanRedo => _history.CanRedo;

    /// <summary>Vrai si le document a été modifié depuis son ouverture ou son dernier enregistrement.</summary>
    public bool IsDirty => _history.IsDirty;

    // ----- Document -----

    /// <summary>Remplace le document (nouveau ou ouvert) et repart d’un historique vide.</summary>
    public void Load(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        ReplaceDocument(document);
        _history.Reset(Document);
        RaiseHistoryChanged();
    }

    /// <summary>Nouveau document vide.</summary>
    public void New() => Load(new DiagramDocument());

    /// <summary>
    /// Avant un enregistrement : un document jamais nommé prend le nom du fichier.
    /// Renvoie l’ancien titre, à restaurer par <see cref="RestoreTitle"/> si l’enregistrement échoue.
    /// </summary>
    public string PrepareTitleForSave(string fileTitle)
    {
        var previous = Document.Title;
        if (previous == DiagramDocument.UntitledTitle && !string.IsNullOrWhiteSpace(fileTitle))
            Document.Title = fileTitle;
        return previous;
    }

    public void RestoreTitle(string title) => Document.Title = title;

    /// <summary>Le document courant devient la version enregistrée.</summary>
    public void MarkSaved()
    {
        _history.MarkSaved(Document);
        RaiseHistoryChanged();
    }

    /// <summary>Le document n’a jamais été enregistré (diagramme importé) : fermer l’onglet demandera confirmation.</summary>
    public void MarkUnsaved()
    {
        _history.MarkUnsaved();
        RaiseHistoryChanged();
    }

    // ----- Historique -----

    public bool Undo() => Restore(_history.Undo());

    public bool Redo() => Restore(_history.Redo());

    /// <summary>Enregistre dans l’historique les aperçus en cours ; renvoie vrai si le document a changé.</summary>
    public bool Commit() => Record(coalesceTextInput: false);

    /// <summary>Termine la fusion des saisies de texte (appelé après une pause de saisie).</summary>
    public void EndTextInputCoalescing() => _history.EndTextInputCoalescing();

    // ----- Mécanique interne -----

    private void ReplaceDocument(DiagramDocument document)
    {
        Document = document;
        LayerOrdering.Normalize(Document);
        foreach (var node in Document.Nodes)
            TextNodeSizing.UpdateHeight(node, _textMeasurer);
        _index.Rebuild(Document);
        _frozen = null;
        _pending = new ChangeSet { DocumentReplaced = true, LayersChanged = true };
        Flush();
    }

    private bool Restore(DiagramDocument? snapshot)
    {
        if (snapshot is null)
            return false;

        ReplaceDocument(snapshot);
        RaiseHistoryChanged();
        return true;
    }

    private void ApplyTitle(DiagramNode node, string title)
    {
        node.Title = title ?? string.Empty;
        TextNodeSizing.UpdateHeight(node, _textMeasurer);
        TouchNode(node.Id);
    }

    private void ApplyBody(DiagramNode node, string body)
    {
        node.Body = body ?? string.Empty;
        TextNodeSizing.UpdateHeight(node, _textMeasurer);
        TouchNode(node.Id);
    }

    private void UpdateNodes(IEnumerable<Guid> nodeIds, Action<DiagramNode> change)
    {
        var nodes = ResolveNodes(nodeIds);
        if (nodes.Count == 0)
            return;

        foreach (var node in nodes)
        {
            change(node);
            TextNodeSizing.UpdateHeight(node, _textMeasurer);
            TouchNode(node.Id);
        }
        Record();
    }

    private void UpdateEdge(Guid edgeId, Action<DiagramEdge> change, bool coalesceTextInput = false)
    {
        if (!_index.TryGetEdge(edgeId, out var edge))
            return;

        change(edge);
        _pending.Edges.Add(edge.Id);
        Record(coalesceTextInput);
    }

    private List<DiagramNode> ResolveNodes(IEnumerable<Guid> nodeIds) =>
        nodeIds.Distinct()
            .Select(id => _index.TryGetNode(id, out var node) ? node : null)
            .OfType<DiagramNode>()
            .ToList();

    private void RemoveEdge(DiagramEdge edge)
    {
        // Les autres liens de ses formes peuvent se resserrer vers le centre : ils sont redessinés aussi.
        foreach (var neighbor in _index.GetAdjacentEdges(edge.SourceId).Concat(_index.GetAdjacentEdges(edge.TargetId)))
            _pending.Edges.Add(neighbor.Id);
        Document.Edges.Remove(edge);
        _pending.Edges.Add(edge.Id);
    }

    /// <summary>Un groupe réduit à une seule forme n’est plus un groupe (le format l’interdit).</summary>
    private void DissolveIncompleteGroups()
    {
        foreach (var group in Document.Nodes.Where(node => node.GroupId is not null).GroupBy(node => node.GroupId))
        {
            if (group.Count() >= 2)
                continue;

            foreach (var node in group)
            {
                node.GroupId = null;
                _pending.Nodes.Add(node.Id);
            }
        }
    }

    /// <summary>Note la forme et ses liens comme modifiés.</summary>
    private void TouchNode(Guid nodeId)
    {
        _pending.Nodes.Add(nodeId);
        foreach (var edge in _index.GetAdjacentEdges(nodeId))
            _pending.Edges.Add(edge.Id);
    }

    private static double Clamp(double value, double maximum) => Math.Max(0, Math.Min(value, maximum));

    private bool Record(bool coalesceTextInput = false)
    {
        ReleaseFrozenOrders();
        Flush();
        var canUndo = _history.CanUndo;
        var canRedo = _history.CanRedo;
        var wasDirty = _history.IsDirty;
        var changed = _history.Record(Document, coalesceTextInput);
        if (changed || canUndo != _history.CanUndo || canRedo != _history.CanRedo || wasDirty != _history.IsDirty)
            RaiseHistoryChanged();
        return changed;
    }

    private void Flush()
    {
        if (_pending.IsEmpty)
            return;

        var change = _pending;
        _pending = new ChangeSet();
        _arrangement = null;
        AddSpreadNeighbors(change);
        Changed?.Invoke(this, new DiagramChangedEventArgs(change.DocumentReplaced, change.Nodes, change.Edges, change.LayersChanged));
    }

    /// <summary>
    /// Un lien modifié peut en écarter d’autres sur ses deux formes (<see cref="EdgeEndSpreading"/>) : les autres liens
    /// de ces formes sont signalés eux aussi, pour être redessinés. Hors glissement, il peut aussi en dénouer d’autres,
    /// sur n’importe quelle forme qu’il croise : tous les liens sont alors signalés.
    /// </summary>
    private void AddSpreadNeighbors(ChangeSet change)
    {
        if (change.DocumentReplaced || change.Edges.Count == 0)
            return;
        if (_frozen is null)
        {
            foreach (var edge in Document.Edges)
                change.Edges.Add(edge.Id);
            return;
        }
        foreach (var edgeId in change.Edges.ToList())
        {
            if (!_index.TryGetEdge(edgeId, out var edge))
                continue;
            foreach (var neighbor in _index.GetAdjacentEdges(edge.SourceId).Concat(_index.GetAdjacentEdges(edge.TargetId)))
                change.Edges.Add(neighbor.Id);
        }
    }

    private void RaiseHistoryChanged() => HistoryChanged?.Invoke(this, EventArgs.Empty);
}
