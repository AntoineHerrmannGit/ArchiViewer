using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Editing.Changes;
using ArchiViewer.Editing.History;
using ArchiViewer.Editing.Indexing;
using ArchiViewer.Editing.Layers;
using ArchiViewer.Editing.Text;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Editing;

/// <summary>
/// Détient le document, son index et son historique ; toutes les modifications passent par ici.
/// Chaque opération enregistre une entrée d’historique, sauf les aperçus (<c>Preview…</c>)
/// des interactions en cours, que <see cref="Commit"/> enregistre à la fin du geste.
/// Les invariants du format sont maintenus : coordonnées positives, pas de lien d’une forme vers elle-même,
/// groupes d’au moins deux formes, hauteur des textes mesurée, plans renumérotés après remplacement.
/// </summary>
public sealed class DiagramEditor
{
    private readonly IEdgeShapeBuilder _edgeShapes;
    private readonly INodeTextMeasurer _textMeasurer;
    private readonly DiagramHistory _history = new();
    private readonly DiagramIndex _index = new();
    private ChangeSet _pending = new();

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

    // ----- Historique -----

    public bool Undo() => Restore(_history.Undo());

    public bool Redo() => Restore(_history.Redo());

    /// <summary>Enregistre dans l’historique les aperçus en cours ; renvoie vrai si le document a changé.</summary>
    public bool Commit() => Record(coalesceTextInput: false);

    /// <summary>Termine la fusion des saisies de texte (appelé après une pause de saisie).</summary>
    public void EndTextInputCoalescing() => _history.EndTextInputCoalescing();

    // ----- Formes -----

    /// <summary>
    /// Ajoute une forme centrée sur <paramref name="center"/>, décalée en cascade de 35 en 35
    /// selon le nombre de formes, et maintenue dans le canevas.
    /// </summary>
    public DiagramNode AddNode(DiagramShapeKind shape, Point2D center, Size2D canvasSize)
    {
        var isText = shape == DiagramShapeKind.Text;
        var offset = Document.Nodes.Count % 6 * 35;
        var node = new DiagramNode
        {
            Shape = shape,
            LayerOrder = LayerOrdering.GetFrontLayerOrder(Document),
            Title = shape switch
            {
                DiagramShapeKind.Ellipse => "Étape",
                DiagramShapeKind.Diamond => "Décision",
                DiagramShapeKind.Text => "Texte",
                _ => "Nouvelle forme"
            },
            Height = isText ? TextNodeSizing.InitialHeight : DiagramNode.DefaultHeight,
            BorderStyle = isText ? LineStyle.Transparent : LineStyle.Solid,
            BorderColor = isText ? ColorEnum.Transparent : ColorEnum.Blue
        };
        TextNodeSizing.UpdateHeight(node, _textMeasurer);
        node.X = Clamp(center.X - node.Width / 2 + offset, canvasSize.Width - node.Width);
        node.Y = Clamp(center.Y - node.Height / 2 + offset, canvasSize.Height - node.Height);

        Document.Nodes.Add(node);
        _index.Rebuild(Document);
        _pending.Nodes.Add(node.Id);
        _pending.LayersChanged = true;
        Record();
        return node;
    }

    /// <summary>
    /// Aperçu d’un déplacement : chaque forme part de sa position initiale et se décale de <paramref name="delta"/>,
    /// sans jamais passer en coordonnées négatives.
    /// </summary>
    public void PreviewMoveNodes(IReadOnlyDictionary<Guid, Point2D> startPositions, Vector2D delta)
    {
        foreach (var (nodeId, start) in startPositions)
        {
            if (!_index.TryGetNode(nodeId, out var node))
                continue;

            node.X = Math.Max(0, start.X + delta.X);
            node.Y = Math.Max(0, start.Y + delta.Y);
            TouchNode(node.Id);
        }
        Flush();
    }

    /// <summary>Modifie le titre d’une forme. La saisie au clavier (<paramref name="coalesceTextInput"/>) est fusionnée dans l’historique.</summary>
    public void SetNodeTitle(Guid nodeId, string title, bool coalesceTextInput = false)
    {
        if (!_index.TryGetNode(nodeId, out var node))
            return;

        ApplyTitle(node, title);
        Record(coalesceTextInput);
    }

    /// <summary>Aperçu d’une édition du titre sur place (validée par <see cref="Commit"/>).</summary>
    public void PreviewNodeTitle(Guid nodeId, string title)
    {
        if (!_index.TryGetNode(nodeId, out var node))
            return;

        ApplyTitle(node, title);
        Flush();
    }

    /// <summary>Change la forme ; un texte qui devient une autre forme retrouve la hauteur 100.</summary>
    public void SetShape(IEnumerable<Guid> nodeIds, DiagramShapeKind shape) =>
        UpdateNodes(nodeIds, node =>
        {
            var wasText = node.IsText;
            node.Shape = shape;
            if (wasText && shape != DiagramShapeKind.Text)
                node.Height = DiagramNode.DefaultHeight;
        });

    public void SetTextAlignment(IEnumerable<Guid> nodeIds, DiagramTextAlignment alignment) =>
        UpdateNodes(nodeIds, node => node.TextAlignment = alignment);

    public void SetFilling(IEnumerable<Guid> nodeIds, FillingStyle filling) =>
        UpdateNodes(nodeIds, node => node.Filling = filling);

    public void SetFillColor(IEnumerable<Guid> nodeIds, ColorEnum color) =>
        UpdateNodes(nodeIds, node => node.FillColor = color);

    public void SetBorderColor(IEnumerable<Guid> nodeIds, ColorEnum color) =>
        UpdateNodes(nodeIds, node => node.BorderColor = color);

    public void SetBorderStyle(IEnumerable<Guid> nodeIds, LineStyle style) =>
        UpdateNodes(nodeIds, node => node.BorderStyle = style);

    /// <summary>Épaisseur du contour (au moins 1).</summary>
    public void SetBorderThickness(IEnumerable<Guid> nodeIds, int thickness) =>
        UpdateNodes(nodeIds, node => node.BorderThickness = Math.Max(1, thickness));

    /// <summary>Couleur du texte ; null pour la couleur du thème. La couleur transparente est refusée.</summary>
    public void SetTextColor(IEnumerable<Guid> nodeIds, ColorEnum? color)
    {
        if (color == ColorEnum.Transparent)
            throw new ArgumentException("Le texte ne peut pas être transparent.", nameof(color));

        UpdateNodes(nodeIds, node => node.TextColor = color);
    }

    /// <summary>Intègre une image (déjà vérifiée par l’appelant) ou la retire (null).</summary>
    public void SetImage(Guid nodeId, byte[]? imageData) =>
        UpdateNodes([nodeId], node => node.ImageData = imageData is { Length: > 0 } ? imageData : null);

    /// <summary>Formes du groupe de la forme (ou la forme seule).</summary>
    public IReadOnlyList<DiagramNode> GetGroupMembers(Guid nodeId)
    {
        if (!_index.TryGetNode(nodeId, out var node))
            return [];

        return node.GroupId is { } groupId
            ? Document.Nodes.Where(member => member.GroupId == groupId).ToList()
            : [node];
    }

    /// <summary>Groupe les formes (au moins deux) ; renvoie l’identifiant du groupe, ou null.</summary>
    public Guid? Group(IEnumerable<Guid> nodeIds)
    {
        var nodes = ResolveNodes(nodeIds);
        if (nodes.Count < 2)
            return null;

        var groupId = Guid.NewGuid();
        foreach (var node in nodes)
        {
            node.GroupId = groupId;
            _pending.Nodes.Add(node.Id);
        }
        Record();
        return groupId;
    }

    /// <summary>Dissout tous les groupes auxquels appartiennent les formes ; renvoie vrai s’il y en avait.</summary>
    public bool Ungroup(IEnumerable<Guid> nodeIds)
    {
        var groupIds = ResolveNodes(nodeIds)
            .Where(node => node.GroupId is not null)
            .Select(node => node.GroupId!.Value)
            .ToHashSet();
        if (groupIds.Count == 0)
            return false;

        foreach (var node in Document.Nodes.Where(node => node.GroupId is { } id && groupIds.Contains(id)))
        {
            node.GroupId = null;
            _pending.Nodes.Add(node.Id);
        }
        Record();
        return true;
    }

    /// <summary>
    /// Supprime des formes : les liens dont elles sont la source disparaissent,
    /// elles sont retirées des cibles des autres liens (un lien sans cible disparaît).
    /// </summary>
    public bool DeleteNodes(IEnumerable<Guid> nodeIds)
    {
        var ids = ResolveNodes(nodeIds).Select(node => node.Id).ToHashSet();
        if (ids.Count == 0)
            return false;

        foreach (var edge in Document.Edges.ToArray())
        {
            if (ids.Contains(edge.SourceId))
            {
                RemoveEdge(edge);
                continue;
            }

            var targetIds = edge.GetTargetIds().ToList();
            if (!targetIds.Any(ids.Contains))
                continue;

            var remaining = targetIds.Where(id => !ids.Contains(id)).ToList();
            if (remaining.Count == 0)
            {
                RemoveEdge(edge);
                continue;
            }

            edge.SetTargetIds(remaining);
            _pending.Edges.Add(edge.Id);
        }

        Document.Nodes.RemoveAll(node => ids.Contains(node.Id));
        _pending.Nodes.UnionWith(ids);
        DissolveIncompleteGroups();
        _pending.LayersChanged = true;
        _index.Rebuild(Document);
        Record();
        return true;
    }

    /// <summary>
    /// Décale toutes les formes, historique compris, sans créer d’entrée d’historique
    /// (extension du canevas vers la gauche ou vers le haut).
    /// </summary>
    public void TranslateAll(double offsetX, double offsetY)
    {
        if (offsetX == 0 && offsetY == 0)
            return;

        foreach (var node in Document.Nodes)
        {
            node.X += offsetX;
            node.Y += offsetY;
            TouchNode(node.Id);
        }
        _history.Translate(offsetX, offsetY);
        Flush();
    }

    /// <summary>Place les formes aux positions données (mise en page) et réinitialise les tracés réglés.</summary>
    public bool ApplyNodePositions(IReadOnlyDictionary<Guid, Point2D> positions)
    {
        foreach (var node in Document.Nodes)
        {
            if (!positions.TryGetValue(node.Id, out var position))
                continue;

            node.X = Math.Max(0, position.X);
            node.Y = Math.Max(0, position.Y);
            TouchNode(node.Id);
        }

        foreach (var edge in Document.Edges)
        {
            edge.ClearRouteOffsets();
            _pending.Edges.Add(edge.Id);
        }
        return Record();
    }

    /// <summary>Remesure les formes « Texte » (police du diagramme changée), sans entrée d’historique.</summary>
    public void RemeasureTextNodes()
    {
        foreach (var node in Document.Nodes)
        {
            if (TextNodeSizing.UpdateHeight(node, _textMeasurer))
                TouchNode(node.Id);
        }
        Flush();
    }

    // ----- Liens -----

    /// <summary>Crée un lien entre deux formes distinctes ; renvoie null si c’est impossible.</summary>
    public DiagramEdge? AddEdge(Guid sourceId, Guid targetId, EdgeDirection direction, EdgeRouting routing)
    {
        if (sourceId == targetId || !_index.ContainsNode(sourceId) || !_index.ContainsNode(targetId))
            return null;

        var edge = new DiagramEdge
        {
            SourceId = sourceId,
            TargetId = targetId,
            Direction = direction,
            Routing = routing,
            LayerOrder = LayerOrdering.GetFrontLayerOrder(Document)
        };
        Document.Edges.Add(edge);
        _index.Rebuild(Document);
        _pending.Edges.Add(edge.Id);
        _pending.LayersChanged = true;
        Record();
        return edge;
    }

    /// <summary>Change la source et les cibles d’un lien ; refusé (faux) si une cible est la source.</summary>
    public bool SetEdgeEndpoints(Guid edgeId, Guid sourceId, IReadOnlyList<Guid> targetIds)
    {
        if (!_index.TryGetEdge(edgeId, out var edge) || targetIds.Count == 0 ||
            targetIds.Contains(sourceId) || targetIds.Distinct().Count() != targetIds.Count ||
            !_index.ContainsNode(sourceId) || !targetIds.All(_index.ContainsNode))
            return false;

        if (edge.SourceId == sourceId && edge.GetTargetIds().SequenceEqual(targetIds))
            return true;

        edge.SourceId = sourceId;
        edge.SetTargetIds(targetIds);
        _index.Rebuild(Document);
        _pending.Edges.Add(edge.Id);
        Record();
        return true;
    }

    public void SetEdgeLabel(Guid edgeId, string label, bool coalesceTextInput = false) =>
        UpdateEdge(edgeId, edge => edge.Label = label ?? string.Empty, coalesceTextInput);

    public void SetEdgeDirection(Guid edgeId, EdgeDirection direction) =>
        UpdateEdge(edgeId, edge => edge.Direction = direction);

    public void SetEdgeRouting(Guid edgeId, EdgeRouting routing) =>
        UpdateEdge(edgeId, edge => edge.Routing = routing);

    public void SetEdgeStrokeStyle(Guid edgeId, LineStyle style) =>
        UpdateEdge(edgeId, edge => edge.StrokeStyle = style);

    public void SetEdgeStrokeColor(Guid edgeId, ColorEnum color) =>
        UpdateEdge(edgeId, edge => edge.StrokeColor = color);

    /// <summary>Nombre de coudes Manhattan (1 ou 2) ; un changement efface le point milieu.</summary>
    public void SetManhattanBendCount(Guid edgeId, int bendCount)
    {
        if (bendCount is not (1 or 2))
            throw new ArgumentOutOfRangeException(nameof(bendCount), bendCount, "Un tracé Manhattan a un ou deux coudes.");

        UpdateEdge(edgeId, edge =>
        {
            if (edge.ManhattanBendCount == bendCount)
                return;

            edge.ManhattanBendCount = bendCount;
            edge.ManhattanPointOffsetX = null;
            edge.ManhattanPointOffsetY = null;
        });
    }

    /// <summary>Efface les réglages de la spline.</summary>
    public void ResetSpline(Guid edgeId) => UpdateEdge(edgeId, edge => edge.ClearSplineOffsets());

    /// <summary>Revient à un tracé Manhattan à un coude sans point milieu.</summary>
    public void ResetManhattan(Guid edgeId)
    {
        if (!_index.TryGetEdge(edgeId, out var edge) || edge.Routing != EdgeRouting.Manhattan)
            return;

        UpdateEdge(edgeId, target =>
        {
            target.ManhattanPointOffsetX = null;
            target.ManhattanPointOffsetY = null;
            target.ManhattanBendCount = 1;
        });
    }

    /// <summary>Forme actuelle d’un lien, ou null si sa source ou toutes ses cibles manquent.</summary>
    public EdgeShape? GetEdgeShape(Guid edgeId)
    {
        if (!_index.TryGetEdge(edgeId, out var edge) || _index.GetSource(edge) is not { } source)
            return null;

        var targets = _index.GetTargets(edge);
        return targets.Count == 0 ? null : _edgeShapes.Build(edge, source, targets);
    }

    /// <summary>
    /// Aperçu du déplacement du libellé : <paramref name="delta"/> depuis les décalages de départ,
    /// projeté sur la tangente et la perpendiculaire du lien, borné.
    /// </summary>
    public void PreviewEdgeLabelDrag(Guid edgeId, double startAlong, double startPerpendicular, Vector2D delta)
    {
        if (!_index.TryGetEdge(edgeId, out var edge) || GetEdgeShape(edgeId) is not { } shape)
            return;

        var (along, perpendicular) = EdgeLabelPlacement.GetDraggedOffsets(shape.LabelTangent, startAlong, startPerpendicular, delta);
        if (along == edge.LabelOffsetAlong && perpendicular == edge.LabelOffsetPerpendicular)
            return;

        edge.LabelOffsetAlong = along;
        edge.LabelOffsetPerpendicular = perpendicular;
        _pending.Edges.Add(edge.Id);
        Flush();
    }

    /// <summary>Aperçu du déplacement de la poignée d’édition d’un lien à cible unique.</summary>
    public void PreviewEditHandleDrag(Guid edgeId, Point2D point)
    {
        if (!_index.TryGetEdge(edgeId, out var edge) || edge.HasMultipleTargets ||
            _index.GetSource(edge) is not { } source || !_index.TryGetNode(edge.TargetId, out var target))
            return;

        if (_edgeShapes.DragEditHandle(edge, source, target, point) is not { } adjustment)
            return;

        adjustment.ApplyTo(edge);
        _pending.Edges.Add(edge.Id);
        Flush();
    }

    /// <summary>
    /// Liens fusionnables avec le lien donné (lui d’abord) : même source, sens, tracé, style,
    /// couleur et libellé, sans cible égale à la source. Vide si le lien lui-même n’est pas fusionnable.
    /// </summary>
    public IReadOnlyList<DiagramEdge> GetMergeableOutgoingEdges(Guid edgeId)
    {
        if (!_index.TryGetEdge(edgeId, out var selected))
            return [];

        var candidates = Document.Edges
            .Where(edge => edge.SourceId == selected.SourceId &&
                           edge.Direction == selected.Direction &&
                           edge.Routing == selected.Routing &&
                           edge.StrokeStyle == selected.StrokeStyle &&
                           edge.StrokeColor == selected.StrokeColor &&
                           string.Equals(edge.Label, selected.Label, StringComparison.Ordinal) &&
                           edge.GetTargetIds().All(targetId => targetId != edge.SourceId))
            .ToList();
        if (!candidates.Contains(selected))
            return [];

        return [selected, .. candidates.Where(edge => edge.Id != selected.Id)];
    }

    /// <summary>Nombre de cibles distinctes qu’aurait le lien fusionné.</summary>
    public int GetMergedTargetCount(Guid edgeId) =>
        GetMergeableOutgoingEdges(edgeId).SelectMany(edge => edge.GetTargetIds()).Distinct().Count();

    /// <summary>
    /// Fusionne les liens fusionnables en un lien multi-cibles (le lien donné est conservé,
    /// ses réglages de tracé sont effacés). Renvoie vrai si la fusion a eu lieu.
    /// </summary>
    public bool MergeOutgoingEdges(Guid edgeId)
    {
        var edges = GetMergeableOutgoingEdges(edgeId);
        var targetIds = edges.SelectMany(edge => edge.GetTargetIds()).Distinct().ToList();
        if (edges.Count < 2 || targetIds.Count < 2)
            return false;

        var selected = edges[0];
        selected.SetTargetIds(targetIds);
        selected.ClearRouteOffsets();
        _pending.Edges.Add(selected.Id);
        foreach (var edge in edges.Skip(1))
            RemoveEdge(edge);

        _pending.LayersChanged = true;
        _index.Rebuild(Document);
        Record();
        return true;
    }

    public bool DeleteEdge(Guid edgeId)
    {
        if (!_index.TryGetEdge(edgeId, out var edge))
            return false;

        RemoveEdge(edge);
        _pending.LayersChanged = true;
        _index.Rebuild(Document);
        Record();
        return true;
    }

    // ----- Plans -----

    /// <summary>Formes et liens du plus en arrière au plus en avant.</summary>
    public IReadOnlyList<LayerEntry> GetLayerEntries() => LayerOrdering.GetEntries(Document);

    public bool MoveToFront(IEnumerable<LayerEntry> entries) => MoveToLayer(entries, int.MaxValue);

    public bool MoveToBack(IEnumerable<LayerEntry> entries) => MoveToLayer(entries, 0);

    /// <summary>Place les éléments à la position donnée de l’empilement.</summary>
    public bool MoveToLayer(IEnumerable<LayerEntry> entries, int position)
    {
        if (!LayerOrdering.Move(Document, entries, position))
            return false;

        _pending.LayersChanged = true;
        Record();
        return true;
    }

    // ----- Mécanique interne -----

    private void ReplaceDocument(DiagramDocument document)
    {
        Document = document;
        LayerOrdering.Normalize(Document);
        foreach (var node in Document.Nodes)
            TextNodeSizing.UpdateHeight(node, _textMeasurer);
        _index.Rebuild(Document);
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
        Changed?.Invoke(this, new DiagramChangedEventArgs(change.DocumentReplaced, change.Nodes, change.Edges, change.LayersChanged));
    }

    private void RaiseHistoryChanged() => HistoryChanged?.Invoke(this, EventArgs.Empty);

    private sealed class ChangeSet
    {
        public bool DocumentReplaced { get; set; }
        public bool LayersChanged { get; set; }
        public HashSet<Guid> Nodes { get; } = [];
        public HashSet<Guid> Edges { get; } = [];
        public bool IsEmpty => !DocumentReplaced && !LayersChanged && Nodes.Count == 0 && Edges.Count == 0;
    }
}
