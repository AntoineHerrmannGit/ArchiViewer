using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Editing.Layers;
using ArchiViewer.Editing.Routes;
using ArchiViewer.Editing.Text;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Editing;

public sealed partial class DiagramEditor
{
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
}
