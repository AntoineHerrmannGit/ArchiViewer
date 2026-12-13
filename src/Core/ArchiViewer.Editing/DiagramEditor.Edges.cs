using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Editing.Layers;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Editing;

public sealed partial class DiagramEditor
{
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
}
