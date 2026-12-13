using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>
/// Création des liens et rattachement de leurs extrémités, à la manière d’Excalidraw : les points d’attache de la forme
/// survolée sont proposés, un point proche aimante la souris et fixe l’extrémité ; ailleurs dans la forme, l’extrémité
/// reste automatique.
/// </summary>
public sealed partial class DiagramViewModel
{
    /// <summary>Distance en dessous de laquelle un point d’attache aimante la souris.</summary>
    public const double AnchorSnapRadius = 12;

    /// <summary>Déplacement au-delà duquel un clic devient un glissement.</summary>
    private const double DragThreshold = 4;

    private LinePreview? _linePreview;
    private AnchorHints? _anchorHints;

    /// <summary>Trait provisoire du lien en cours de création ou de l’extrémité déplacée, ou null.</summary>
    public LinePreview? LinePreview
    {
        get => _linePreview;
        private set => SetProperty(ref _linePreview, value);
    }

    /// <summary>Points d’attache proposés sur la forme visée, ou null.</summary>
    public AnchorHints? AnchorHints
    {
        get => _anchorHints;
        private set => SetProperty(ref _anchorHints, value);
    }

    /// <summary>
    /// Souris déplacée sans bouton enfoncé : en mode liaison, propose les points d’attache de la forme survolée et,
    /// après le clic sur la source, fait suivre le trait provisoire.
    /// </summary>
    public void PointerHover(Point2D position)
    {
        if (!IsConnectionMode || IsGestureActive)
            return;
        if (_connectionSourceId is { } sourceId && Editor.Index.TryGetNode(sourceId, out var source))
        {
            UpdatePreview(EndPoint(source, _connectionSourceAnchor), position, sourceId);
            return;
        }
        AnchorHints = NodeAt(position) is { } node ? Hints(node, position) : null;
    }

    /// <summary>Clic gauche sur une extrémité du lien sélectionné ; renvoie vrai si la vue doit capturer la souris.</summary>
    public bool PointerDownOnEdgeEnd(Guid edgeId, bool isSource, Point2D position)
    {
        if (!Editor.Index.ContainsEdge(edgeId))
            return false;

        FinishTitleEdit(commit: true);
        if (Selection.EdgeId != edgeId)
            SelectEdge(edgeId);
        _gesture = new Gesture(GestureKind.MoveEdgeEnd, position, EdgeId: edgeId, IsSource: isSource);
        UpdateLinePreview(position);
        return true;
    }

    /// <summary>Forme sous <paramref name="position"/> (la plus en avant), points d’attache débordants compris.</summary>
    public DiagramNode? NodeAt(Point2D position) =>
        Editor.Document.Nodes
            .Where(node => position.X >= node.X - AnchorSnapRadius && position.X <= node.X + node.Width + AnchorSnapRadius &&
                           position.Y >= node.Y - AnchorSnapRadius && position.Y <= node.Y + node.Height + AnchorSnapRadius)
            .OrderBy(node => position.X >= node.X && position.X <= node.X + node.Width &&
                             position.Y >= node.Y && position.Y <= node.Y + node.Height ? 1 : 0)
            .ThenBy(node => node.LayerOrder)
            .LastOrDefault();

    /// <summary>Appui sur une forme en mode liaison : choisit la source, ou termine le lien commencé par un clic.</summary>
    private bool BeginConnection(DiagramNode node, Point2D position)
    {
        var anchor = EdgeAnchorGeometry.Nearest(node, position, AnchorSnapRadius);
        if (_connectionSourceId is { } sourceId)
        {
            if (sourceId != node.Id)
                CreateEdge(sourceId, _connectionSourceAnchor, node, anchor);
            return false;
        }

        _gesture = new Gesture(GestureKind.Connect, position, NodeId: node.Id, Anchor: anchor);
        UpdateLinePreview(position);
        return true;
    }

    /// <summary>Fin d’un appui en mode liaison : un clic choisit la source ; un glissement crée le lien.</summary>
    private void FinishConnectionGesture(Gesture gesture, Point2D position)
    {
        if (!Editor.Index.TryGetNode(gesture.NodeId, out var source))
        {
            ClearLinePreview();
            return;
        }

        if (!gesture.Moved)
        {
            _connectionSourceId = source.Id;
            _connectionSourceAnchor = gesture.Anchor;
            UpdatePreview(EndPoint(source, gesture.Anchor), position, source.Id);
            Status.Message = $"Source : {source.Title}. Cliquez sur une forme cible.";
            return;
        }

        if (NodeAt(position) is not { } target || target.Id == source.Id)
        {
            CancelConnection();
            Status.Message = "Création du lien annulée";
            return;
        }
        CreateEdge(source.Id, gesture.Anchor, target, EdgeAnchorGeometry.Nearest(target, position, AnchorSnapRadius));
    }

    private void CreateEdge(Guid sourceId, EdgeAnchor? sourceAnchor, DiagramNode target, EdgeAnchor? targetAnchor)
    {
        var candidate = new DiagramEdge { SourceId = sourceId, TargetId = target.Id, Direction = NewEdgeDirection };
        if (Editor.FindCycleWith(candidate) is { } cycle)
        {
            CancelConnection();
            Status.Message = CycleRefusedMessage(cycle);
            return;
        }

        Editor.AddEdge(sourceId, target.Id, NewEdgeDirection, NewEdgeRouting, sourceAnchor, targetAnchor);
        AfterEdit();
        CancelConnection();
        Status.Message = "Lien créé";
    }

    /// <summary>Fin du déplacement d’une extrémité : rattachée à la forme visée, au point d’attache aimanté ou non.</summary>
    private void FinishEdgeEndGesture(Gesture gesture, Point2D position)
    {
        ClearLinePreview();
        if (!gesture.Moved || !Editor.Index.TryGetEdge(gesture.EdgeId, out var edge))
            return;

        if (NodeAt(position) is not { } node)
        {
            Status.Message = "Extrémité du lien inchangée : relâchez-la sur une forme";
            return;
        }
        var otherId = gesture.IsSource ? edge.TargetId : edge.SourceId;
        if (node.Id == otherId)
        {
            Status.Message = "Un lien ne peut pas relier une forme à elle-même";
            return;
        }

        var candidate = edge.Clone();
        if (gesture.IsSource)
            candidate.SourceId = node.Id;
        else
            candidate.TargetId = node.Id;
        if (Editor.FindCycleWith(candidate) is { } cycle)
        {
            Status.Message = CycleRefusedMessage(cycle);
            return;
        }

        var anchor = EdgeAnchorGeometry.Nearest(node, position, AnchorSnapRadius);
        if (Editor.SetEdgeEnd(edge.Id, gesture.IsSource, node.Id, anchor))
        {
            AfterEdit(anchor is null ? "Extrémité du lien rattachée à la forme" : "Extrémité du lien fixée au point d’attache");
            RaiseSelectionChanged();
        }
    }

    /// <summary>Trait provisoire et points proposés pendant un geste de liaison ou de déplacement d’extrémité.</summary>
    private void UpdateLinePreview(Point2D position)
    {
        switch (_gesture.Kind)
        {
            case GestureKind.Connect when Editor.Index.TryGetNode(_gesture.NodeId, out var source):
                UpdatePreview(EndPoint(source, _gesture.Anchor), position, source.Id);
                break;

            case GestureKind.MoveEdgeEnd when Editor.Index.TryGetEdge(_gesture.EdgeId, out var edge) &&
                                              GetEdgeShape(edge.Id) is { } shape:
                var fixedEnd = _gesture.IsSource
                    ? shape.Figure.Segments is [.., var last] ? last.End : shape.Figure.Start
                    : shape.Figure.Start;
                UpdatePreview(fixedEnd, position, _gesture.IsSource ? edge.TargetId : edge.SourceId);
                break;
        }
    }

    /// <summary>Trait de <paramref name="from"/> vers la souris, aimanté par un point d’attache d’une autre forme.</summary>
    private void UpdatePreview(Point2D from, Point2D position, Guid excludedNodeId)
    {
        var node = NodeAt(position);
        if (node is null || node.Id == excludedNodeId)
        {
            AnchorHints = null;
            LinePreview = new LinePreview(from, position);
            return;
        }
        var hints = Hints(node, position);
        AnchorHints = hints;
        LinePreview = new LinePreview(from, hints.Highlight ?? position);
    }

    private static AnchorHints Hints(DiagramNode node, Point2D position)
    {
        var points = EdgeAnchorGeometry.All(node).Select(anchor => EdgeAnchorGeometry.Point(node, anchor)).ToList();
        Point2D? highlight = EdgeAnchorGeometry.Nearest(node, position, AnchorSnapRadius) is { } anchor
            ? EdgeAnchorGeometry.Point(node, anchor)
            : null;
        return new AnchorHints(points, highlight);
    }

    /// <summary>Point de départ du trait : le point d’attache fixé, sinon le centre de la forme.</summary>
    private static Point2D EndPoint(DiagramNode node, EdgeAnchor? anchor) =>
        anchor is { } fixedPoint ? EdgeAnchorGeometry.Point(node, fixedPoint) : NodeGeometry.GetCenter(node);

    private EdgeShape? GetEdgeShape(Guid edgeId) =>
        TryGetEdgeItem(edgeId, out var item) ? item.Shape : Editor.GetEdgeShape(edgeId);

    private void ClearLinePreview()
    {
        LinePreview = null;
        AnchorHints = null;
    }

    private void ShiftLinePreview(Vector2D shift)
    {
        if (LinePreview is { } line)
            LinePreview = new LinePreview(line.From + shift, line.To + shift);
        if (AnchorHints is { } hints)
            AnchorHints = new AnchorHints(hints.Points.Select(point => point + shift).ToList(), hints.Highlight + shift);
    }
}
