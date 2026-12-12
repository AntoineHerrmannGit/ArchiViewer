using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Editing.Changes;
using ArchiViewer.Editing.History;
using ArchiViewer.Editing.Indexing;
using ArchiViewer.Editing.Layers;
using ArchiViewer.Editing.Routes;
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
public sealed class DiagramEditor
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

    // ----- Formes -----

    /// <summary>
    /// Ajoute une forme centrée sur <paramref name="center"/>, décalée en cascade de 35 en 35
    /// selon le nombre de formes, et maintenue dans le canevas.
    /// </summary>
    public DiagramNode AddNode(DiagramShapeKind shape, Point2D center, Size2D canvasSize)
    {
        var isText = shape == DiagramShapeKind.Text;
        var isNote = shape == DiagramShapeKind.Note;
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
                DiagramShapeKind.Note => "Note",
                _ => "Nouvelle forme"
            },
            Body = isNote ? "Texte de la note" : string.Empty,
            Width = isNote ? NoteLayout.DefaultWidth : new DiagramNode().Width,
            Height = isText ? TextNodeSizing.InitialHeight : DiagramNode.DefaultHeight,
            BorderStyle = isText ? LineStyle.Transparent : LineStyle.Solid,
            BorderColor = isText ? ColorEnum.Transparent : ColorEnum.Blue
        };
        TextNodeSizing.UpdateHeight(node, _textMeasurer);
        node.X = Clamp(center.X - node.Width / 2 + offset, canvasSize.Width - node.Width);
        node.Y = Clamp(center.Y - node.Height / 2 + offset, canvasSize.Height - node.Height);
        return Insert(node);
    }

    /// <summary>
    /// Ajoute une forme préparée par l’appelant (un modèle de bibliothèque), au premier plan, centrée sur
    /// <paramref name="center"/> et maintenue dans le canevas. Avec <paramref name="cascade"/>, elle est décalée en
    /// cascade comme une forme ajoutée par la boîte à outils ; sinon elle est posée exactement (glisser-déposer).
    /// </summary>
    public DiagramNode AddNode(DiagramNode node, Point2D center, Size2D canvasSize, bool cascade)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (Document.Nodes.Any(existing => existing.Id == node.Id))
            throw new ArgumentException("Cette forme appartient déjà au diagramme.", nameof(node));

        var offset = cascade ? Document.Nodes.Count % 6 * 35 : 0;
        node.LayerOrder = LayerOrdering.GetFrontLayerOrder(Document);
        node.GroupId = null;
        TextNodeSizing.UpdateHeight(node, _textMeasurer);
        node.X = Clamp(center.X - node.Width / 2 + offset, canvasSize.Width - node.Width);
        node.Y = Clamp(center.Y - node.Height / 2 + offset, canvasSize.Height - node.Height);
        return Insert(node);
    }

    private DiagramNode Insert(DiagramNode node)
    {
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
    /// <para>
    /// Les points de passage réglés sont recalculés depuis ceux du début du geste (<see cref="WaypointMove"/>), sans
    /// jamais en changer le nombre : intacts sans décalage (un simple clic de sélection), décalés si les deux
    /// extrémités bougent, ajustés si une seule bouge ; le lien revient au tracé automatique si le sien n’est plus
    /// possible. Un lien Manhattan au tracé automatique voit ses coins figés au début du geste : ils restent ensuite
    /// en place comme des points réglés.
    /// </para>
    public void PreviewMoveNodes(IReadOnlyDictionary<Guid, Point2D> startPositions, Vector2D delta)
    {
        if (!ReferenceEquals(startPositions, _moveStarts))
        {
            _moveStarts = startPositions;
            _frozen ??= Arrangement().Result.Memory;
            _moveWaypoints = Document.Edges
                .Where(edge => edge.Waypoints.Count > 0)
                .ToDictionary(edge => edge.Id, edge => edge.Waypoints.ToList());
            _moveAutomatic = [];
            foreach (var edge in Document.Edges)
            {
                if (edge.Routing != EdgeRouting.Manhattan || edge.Waypoints.Count > 0
                    || !(startPositions.ContainsKey(edge.SourceId) || startPositions.ContainsKey(edge.TargetId))
                    || _index.GetSource(edge) is not { } source || _index.GetTarget(edge) is not { } target)
                    continue;
                _moveWaypoints[edge.Id] = WaypointMove.Automatic(edge, source, target, GetEdgeShape(edge.Id)?.EndOffsets ?? EdgeEndOffsets.None);
                _moveAutomatic.Add(edge.Id);
            }
        }

        foreach (var (nodeId, start) in startPositions)
        {
            if (!_index.TryGetNode(nodeId, out var node))
                continue;

            node.X = Math.Max(0, start.X + delta.X);
            node.Y = Math.Max(0, start.Y + delta.Y);
            TouchNode(node.Id);
        }

        foreach (var edge in Document.Edges)
        {
            if (!_moveWaypoints.TryGetValue(edge.Id, out var waypoints))
                continue;

            var sourceMoves = startPositions.ContainsKey(edge.SourceId);
            var targetMoves = startPositions.ContainsKey(edge.TargetId);
            if ((!sourceMoves && !targetMoves) || _index.GetSource(edge) is not { } source || _index.GetTarget(edge) is not { } target)
                continue;

            // Sans décalage (simple clic), un tracé automatique le reste.
            edge.Waypoints = delta.X == 0 && delta.Y == 0 && _moveAutomatic.Contains(edge.Id)
                ? []
                : WaypointMove.Apply(edge.Routing, waypoints, source, target, sourceMoves, targetMoves, delta);
            _pending.Edges.Add(edge.Id);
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

    /// <summary>
    /// Change la forme. Un texte, une note ou une icône suit son contenu ; une forme qui cesse d’en être un retrouve
    /// la hauteur 100. La zone de texte d’une note et le logo sont conservés, et réapparaissent si la forme redevient
    /// une note ou une icône. Seule une forme qui a un logo peut devenir une icône ; les autres sont ignorées.
    /// </summary>
    public void SetShape(IEnumerable<Guid> nodeIds, DiagramShapeKind shape) =>
        UpdateNodes(
            ResolveNodes(nodeIds).Where(node => shape != DiagramShapeKind.Icon || node.HasIcon).Select(node => node.Id),
            node =>
            {
                var followedContent = node.FollowsContent;
                node.Shape = shape;
                if (followedContent && !node.FollowsContent)
                    node.Height = DiagramNode.DefaultHeight;
            });

    /// <summary>Modifie la zone de texte d’une note. La saisie au clavier (<paramref name="coalesceTextInput"/>) est fusionnée dans l’historique.</summary>
    public void SetNodeBody(Guid nodeId, string body, bool coalesceTextInput = false)
    {
        if (!_index.TryGetNode(nodeId, out var node))
            return;

        ApplyBody(node, body);
        Record(coalesceTextInput);
    }

    /// <summary>Aperçu d’une édition de la zone de texte sur place (validée par <see cref="Commit"/>).</summary>
    public void PreviewNodeBody(Guid nodeId, string body)
    {
        if (!_index.TryGetNode(nodeId, out var node))
            return;

        ApplyBody(node, body);
        Flush();
    }

    /// <summary>Affiche ou masque le trait qui sépare le titre de la zone de texte des notes.</summary>
    public void SetBodySeparator(IEnumerable<Guid> nodeIds, bool visible) =>
        UpdateNodes(nodeIds, node => node.ShowBodySeparator = visible);

    /// <summary>
    /// Ordonnée, relative au haut de la forme, où commence la zone de texte d’une note (null pour une autre forme).
    /// Sert à savoir si un double-clic vise le titre ou le texte.
    /// </summary>
    public double? GetNoteBodyTop(Guid nodeId) =>
        _index.TryGetNode(nodeId, out var node) && node.IsNote ? TextNodeSizing.GetNoteBodyTop(node, _textMeasurer) : null;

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
    /// Supprime des formes et les liens dont elles sont la source ou la cible.
    /// </summary>
    public bool DeleteNodes(IEnumerable<Guid> nodeIds)
    {
        var ids = ResolveNodes(nodeIds).Select(node => node.Id).ToHashSet();
        if (ids.Count == 0)
            return false;

        foreach (var edge in Document.Edges.ToArray())
        {
            if (ids.Contains(edge.SourceId) || ids.Contains(edge.TargetId))
                RemoveEdge(edge);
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
        foreach (var edge in Document.Edges.Where(edge => edge.Waypoints.Count > 0))
        {
            edge.Waypoints = edge.Waypoints.Select(point => new DiagramPoint(point.X + offsetX, point.Y + offsetY)).ToList();
            _pending.Edges.Add(edge.Id);
        }
        foreach (var (edgeId, waypoints) in _moveWaypoints)
            _moveWaypoints[edgeId] = waypoints.Select(point => new DiagramPoint(point.X + offsetX, point.Y + offsetY)).ToList();
        _history.Translate(offsetX, offsetY);
        Flush();
    }

    /// <summary>Place les formes aux positions données (mise en page) et réinitialise les tracés réglés.</summary>
    public bool ApplyNodePositions(IReadOnlyDictionary<Guid, Point2D> positions) => ApplyLayout(positions, null);

    /// <summary>
    /// Applique une mise en page en une seule entrée d’historique : positions des formes, puis tracés. Un lien qui a
    /// un tracé calculé passe en Manhattan et suit ses points de passage (aucun : Manhattan automatique) ; les autres
    /// reviennent au tracé automatique. Points de passage et points d’attache sont effacés, sauf les points d’attache
    /// que la mise en page garde (<paramref name="edgeAnchors"/>).
    /// </summary>
    public bool ApplyLayout(
        IReadOnlyDictionary<Guid, Point2D> positions, IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>>? edgeRoutes,
        IReadOnlyDictionary<Guid, EdgeAnchorPair>? edgeAnchors = null)
    {
        ArgumentNullException.ThrowIfNull(positions);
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
            edge.ResetRoute();
            if (edgeRoutes is not null && edgeRoutes.TryGetValue(edge.Id, out var route))
            {
                edge.Routing = EdgeRouting.Manhattan;
                edge.Waypoints = route.Select(point => new DiagramPoint(Math.Max(0, point.X), Math.Max(0, point.Y))).ToList();
            }
            if (edgeAnchors is not null && edgeAnchors.TryGetValue(edge.Id, out var anchors))
                (edge.SourceAnchor, edge.TargetAnchor) = (anchors.Source, anchors.Target);
            _pending.Edges.Add(edge.Id);
        }
        return Record();
    }

    /// <summary>Remesure les formes « Texte » et les notes (police du diagramme changée), sans entrée d’historique.</summary>
    public void RemeasureTextNodes()
    {
        foreach (var node in Document.Nodes)
        {
            if (TextNodeSizing.UpdateHeight(node, _textMeasurer))
                TouchNode(node.Id);
        }
        Flush();
    }

    // ----- Nature et dépendances -----

    /// <summary>
    /// Change la nature du diagramme ; refusé (faux) si l’on passe en diagramme de dépendances alors qu’il contient
    /// une dépendance circulaire, alors indiquée par <paramref name="cycle"/>.
    /// </summary>
    public bool TrySetKind(DiagramKind kind, out DependencyCycle? cycle)
    {
        cycle = null;
        if (Document.Kind == kind)
            return true;

        if (kind == DiagramKind.Dependencies)
        {
            cycle = DependencyGraph.FindCycle(Document);
            if (cycle is not null)
                return false;
        }

        Document.Kind = kind;
        _pending.DocumentReplaced = true;
        Record();
        return true;
    }

    /// <summary>
    /// Dépendance circulaire qu’introduirait ce lien (nouveau, ou version modifiée d’un lien existant de même
    /// identifiant) dans un diagramme de dépendances ; null s’il n’en crée pas, ou si le diagramme est un dessin.
    /// </summary>
    public DependencyCycle? FindCycleWith(DiagramEdge candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (Document.Kind != DiagramKind.Dependencies)
            return null;

        var edges = Document.Edges.Where(edge => edge.Id != candidate.Id).Append(candidate).ToList();
        return DependencyGraph.FindCycle(new DiagramDocument { Nodes = Document.Nodes, Edges = edges });
    }

    // ----- Liens -----

    /// <summary>
    /// Crée un lien entre deux formes distinctes ; renvoie null si c’est impossible, ou si le lien fermerait une
    /// dépendance circulaire dans un diagramme de dépendances.
    /// </summary>
    /// <param name="sourceAnchor">Point d’attache fixé à la source ; null : extrémité automatique.</param>
    /// <param name="targetAnchor">Point d’attache fixé à la cible ; null : extrémité automatique.</param>
    public DiagramEdge? AddEdge(
        Guid sourceId, Guid targetId, EdgeDirection direction, EdgeRouting routing,
        EdgeAnchor? sourceAnchor = null, EdgeAnchor? targetAnchor = null)
    {
        if (sourceId == targetId || !_index.ContainsNode(sourceId) || !_index.ContainsNode(targetId))
            return null;

        var edge = new DiagramEdge
        {
            SourceId = sourceId,
            TargetId = targetId,
            Direction = direction,
            Routing = routing,
            SourceAnchor = sourceAnchor,
            TargetAnchor = targetAnchor,
            LayerOrder = LayerOrdering.GetFrontLayerOrder(Document)
        };
        if (FindCycleWith(edge) is not null)
            return null;

        Document.Edges.Add(edge);
        _index.Rebuild(Document);
        _pending.Edges.Add(edge.Id);
        _pending.LayersChanged = true;
        Record();
        return edge;
    }

    /// <summary>
    /// Change la source et la cible d’un lien ; refusé (faux) si la cible est la source, ou si le lien fermerait une
    /// dépendance circulaire dans un diagramme de dépendances.
    /// </summary>
    public bool SetEdgeEndpoints(Guid edgeId, Guid sourceId, Guid targetId)
    {
        if (!_index.TryGetEdge(edgeId, out var edge) || targetId == sourceId ||
            !_index.ContainsNode(sourceId) || !_index.ContainsNode(targetId))
            return false;

        if (edge.SourceId == sourceId && edge.TargetId == targetId)
            return true;

        var candidate = edge.Clone();
        candidate.SourceId = sourceId;
        candidate.TargetId = targetId;
        if (FindCycleWith(candidate) is not null)
            return false;

        if (edge.SourceId != sourceId)
            edge.SourceAnchor = null;
        if (edge.TargetId != targetId)
            edge.TargetAnchor = null;
        edge.SourceId = sourceId;
        edge.TargetId = targetId;
        edge.Waypoints = [];
        _index.Rebuild(Document);
        _pending.Edges.Add(edge.Id);
        Record();
        return true;
    }

    /// <summary>
    /// Rattache une extrémité d’un lien (la source si <paramref name="isSource"/>) à la forme <paramref name="nodeId"/>,
    /// au point d’attache <paramref name="anchor"/> (null : extrémité automatique), en une entrée d’historique. Les
    /// points de passage sont effacés. Refusé (faux) si les deux extrémités seraient sur la même forme, ou si le lien
    /// fermerait une dépendance circulaire.
    /// </summary>
    public bool SetEdgeEnd(Guid edgeId, bool isSource, Guid nodeId, EdgeAnchor? anchor)
    {
        if (!_index.TryGetEdge(edgeId, out var edge) || !_index.TryGetNode(nodeId, out var node))
            return false;

        var (sourceId, targetId) = isSource ? (nodeId, edge.TargetId) : (edge.SourceId, nodeId);
        if (sourceId == targetId)
            return false;
        var anchorNow = isSource ? edge.SourceAnchor : edge.TargetAnchor;
        var clamped = anchor is { } fixedPoint ? EdgeAnchorGeometry.Clamp(node, fixedPoint) : (EdgeAnchor?)null;
        if (edge.SourceId == sourceId && edge.TargetId == targetId && anchorNow == clamped)
            return true;

        var candidate = edge.Clone();
        candidate.SourceId = sourceId;
        candidate.TargetId = targetId;
        if (FindCycleWith(candidate) is not null)
            return false;

        edge.SourceId = sourceId;
        edge.TargetId = targetId;
        if (isSource)
            edge.SourceAnchor = clamped;
        else
            edge.TargetAnchor = clamped;
        edge.Waypoints = [];
        _index.Rebuild(Document);
        _pending.Edges.Add(edge.Id);
        Record();
        return true;
    }

    public void SetEdgeLabel(Guid edgeId, string label, bool coalesceTextInput = false) =>
        UpdateEdge(edgeId, edge => edge.Label = label ?? string.Empty, coalesceTextInput);

    /// <summary>Change le sens d’un lien ; refusé (faux) s’il fermerait une dépendance circulaire.</summary>
    public bool SetEdgeDirection(Guid edgeId, EdgeDirection direction)
    {
        if (!_index.TryGetEdge(edgeId, out var edge))
            return false;

        var candidate = edge.Clone();
        candidate.Direction = direction;
        if (FindCycleWith(candidate) is not null)
            return false;

        UpdateEdge(edgeId, target => target.Direction = direction);
        return true;
    }

    /// <summary>Change le tracé d’un lien ; ses points de passage éventuels sont effacés.</summary>
    public void SetEdgeRouting(Guid edgeId, EdgeRouting routing) =>
        UpdateEdge(edgeId, edge =>
        {
            if (edge.Routing != routing)
                edge.Waypoints = [];
            edge.Routing = routing;
        });

    public void SetEdgeStrokeStyle(Guid edgeId, LineStyle style) =>
        UpdateEdge(edgeId, edge => edge.StrokeStyle = style);

    public void SetEdgeStrokeColor(Guid edgeId, ColorEnum color) =>
        UpdateEdge(edgeId, edge => edge.StrokeColor = color);

    /// <summary>Revient au tracé automatique : les points de passage réglés et les points d’attache sont effacés.</summary>
    public void ResetEdgeRoute(Guid edgeId)
    {
        if (!_index.TryGetEdge(edgeId, out var edge) || edge.Waypoints.Count == 0 && !edge.HasAnchors)
            return;

        UpdateEdge(edgeId, target => target.ResetRoute());
    }

    /// <summary>
    /// Forme actuelle d’un lien, telle qu’elle est dessinée, ou null si sa source ou sa cible manque (ou si le tracé est
    /// impossible). Elle dépend des autres liens, qui peuvent l’écarter du centre ou décaler sa piste : tous sont
    /// calculés, comme au dessin.
    /// </summary>
    public EdgeShape? GetEdgeShape(Guid edgeId)
    {
        if (!_index.TryGetEdge(edgeId, out var edge) || _index.GetSource(edge) is null || _index.GetTarget(edge) is null)
            return null;

        var (links, result) = Arrangement();
        var index = links.FindIndex(link => ReferenceEquals(link.Edge, edge));
        return index < 0 ? null : result.Shapes[index];
    }

    /// <summary>
    /// Formes de tous les liens, écartées et dénouées comme au dessin (ordre figé pendant un glissement). Le calcul
    /// est gardé tant qu’aucune modification n’est en attente : toute modification passe par <c>_pending</c>, et
    /// <see cref="Flush"/> l’oublie avant de prévenir les vues.
    /// </summary>
    private (List<EdgeLink> Links, EdgeArrangement Result) Arrangement()
    {
        if (_pending.IsEmpty && _arrangement is { } cached)
            return cached;

        var links = new List<EdgeLink>();
        foreach (var edge in Document.Edges)
        {
            if (_index.GetSource(edge) is { } from && _index.GetTarget(edge) is { } to)
                links.Add(new EdgeLink(edge, from, to));
        }
        var arrangement = (links, _edgeShapes.Arrange(links, _frozen, Document.Nodes));
        if (_pending.IsEmpty)
            _arrangement = arrangement;
        return arrangement;
    }

    /// <summary>Fin d’un glissement : l’ordre des extrémités est libéré et tous les liens sont redessinés, dénoués.</summary>
    private void ReleaseFrozenOrders()
    {
        if (_frozen is null)
            return;
        _frozen = null;
        _arrangement = null;
        foreach (var edge in Document.Edges)
            _pending.Edges.Add(edge.Id);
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

    /// <summary>
    /// Aperçu du déplacement d’une poignée d’édition d’un lien : les points du tracé, automatiques ou déjà réglés,
    /// deviennent ses points de passage réglés, en même nombre.
    /// </summary>
    public void PreviewEditHandleDrag(Guid edgeId, int handle, Point2D point)
    {
        if (!_index.TryGetEdge(edgeId, out var edge) ||
            _index.GetSource(edge) is not { } source || !_index.TryGetNode(edge.TargetId, out var target))
            return;

        _frozen ??= Arrangement().Result.Memory;
        var offsets = GetEdgeShape(edgeId)?.EndOffsets ?? EdgeEndOffsets.None;
        if (_edgeShapes.DragEditHandle(edge, source, target, handle, point, offsets) is not { } waypoints)
            return;

        edge.Waypoints = waypoints.Select(waypoint => new DiagramPoint(Math.Max(0, waypoint.X), Math.Max(0, waypoint.Y))).ToList();
        _pending.Edges.Add(edge.Id);
        Flush();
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
