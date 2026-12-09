using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Gestes à la souris. Les positions sont en coordonnées du canevas.</summary>
public sealed partial class DiagramViewModel
{
    /// <summary>Clic gauche sur une forme ; renvoie vrai si la vue doit capturer la souris (déplacement).</summary>
    public bool PointerDownOnNode(Guid nodeId, Point2D position, bool control, int clickCount)
    {
        if (!Editor.Index.TryGetNode(nodeId, out var node))
            return false;

        if (_editingNode is not null)
        {
            if (_editingNode.Id == nodeId)
                return false;
            FinishTitleEdit(commit: true);
        }

        if (IsConnectionMode)
        {
            ConnectTo(node);
            return false;
        }

        if (clickCount >= 2 && !control)
        {
            if (!Selection.NodeIds.Contains(nodeId))
                SelectNode(nodeId);
            // Note : un double-clic sous le titre modifie la zone de texte.
            if (Editor.GetNoteBodyTop(nodeId) is { } bodyTop && position.Y - node.Y >= bodyTop)
                BeginBodyEdit(nodeId);
            else
                BeginTitleEdit(nodeId);
            return false;
        }

        if (control)
        {
            ToggleNodeSelection(nodeId);
            return false;
        }

        if (!Selection.NodeIds.Contains(nodeId))
            SelectNode(nodeId);

        var starts = GetSelectedNodes().ToDictionary(selected => selected.Id, selected => new Point2D(selected.X, selected.Y));
        _gesture = new Gesture(GestureKind.MoveNodes, position, starts);
        return true;
    }

    /// <summary>Clic gauche sur le fond du canevas ; renvoie vrai si la vue doit capturer la souris (rectangle de sélection).</summary>
    public bool PointerDownOnCanvas(Point2D position)
    {
        FinishTitleEdit(commit: true);
        if (Selection.EdgeId is not null)
            Selection.Clear();

        if (IsConnectionMode)
        {
            CancelConnection();
            Status.Message = "Création du lien annulée";
            return false;
        }

        _gesture = new Gesture(GestureKind.Marquee, position);
        MarqueeBounds = new Rect2D(position.X, position.Y, 0, 0);
        return true;
    }

    /// <summary>Clic gauche sur le trait d’un lien.</summary>
    public void PointerDownOnEdge(Guid edgeId)
    {
        FinishTitleEdit(commit: true);
        SelectEdge(edgeId);
        Status.Message = "Lien sélectionné — modifiez ses propriétés dans la colonne de droite";
    }

    /// <summary>Clic gauche sur le libellé d’un lien ; renvoie vrai si la vue doit capturer la souris.</summary>
    public bool PointerDownOnEdgeLabel(Guid edgeId, Point2D position)
    {
        if (!Editor.Index.TryGetEdge(edgeId, out var edge))
            return false;

        FinishTitleEdit(commit: true);
        SelectEdge(edgeId);
        _gesture = new Gesture(GestureKind.MoveLabel, position, EdgeId: edgeId,
            StartAlong: edge.LabelOffsetAlong, StartPerpendicular: edge.LabelOffsetPerpendicular);
        return true;
    }

    /// <summary>Clic gauche sur la poignée d’édition d’un lien ; renvoie vrai si la vue doit capturer la souris.</summary>
    public bool PointerDownOnEditHandle(Guid edgeId, Point2D position)
    {
        if (!Editor.Index.ContainsEdge(edgeId))
            return false;

        FinishTitleEdit(commit: true);
        if (Selection.EdgeId != edgeId)
            SelectEdge(edgeId);
        _gesture = new Gesture(GestureKind.MoveEditHandle, position, EdgeId: edgeId);
        return true;
    }

    /// <summary>Déplacement de la souris pendant un geste.</summary>
    public void PointerMove(Point2D position)
    {
        switch (_gesture.Kind)
        {
            case GestureKind.MoveNodes:
                var delta = position - _gesture.Start;
                if (delta.X != 0 || delta.Y != 0)
                    _gesture = _gesture with { Moved = true };
                Editor.PreviewMoveNodes(_gesture.NodeStarts!, delta);
                break;

            case GestureKind.Marquee:
                MarqueeBounds = Rect2D.FromCorners(_gesture.Start, position);
                break;

            case GestureKind.MoveLabel when Editor.Index.TryGetEdge(_gesture.EdgeId, out var edge):
                var along = edge.LabelOffsetAlong;
                var perpendicular = edge.LabelOffsetPerpendicular;
                Editor.PreviewEdgeLabelDrag(_gesture.EdgeId, _gesture.StartAlong, _gesture.StartPerpendicular, position - _gesture.Start);
                if (along != edge.LabelOffsetAlong || perpendicular != edge.LabelOffsetPerpendicular)
                    _gesture = _gesture with { Moved = true };
                break;

            case GestureKind.MoveEditHandle:
                if (position != _gesture.Start)
                    _gesture = _gesture with { Moved = true };
                Editor.PreviewEditHandleDrag(_gesture.EdgeId, position);
                break;
        }
    }

    /// <summary>Relâchement du bouton : termine le geste et l’enregistre dans l’historique.</summary>
    public void PointerUp(Point2D position)
    {
        var gesture = _gesture;
        _gesture = default;
        switch (gesture.Kind)
        {
            case GestureKind.MoveNodes when gesture.Moved:
                Editor.Commit();
                AfterEdit();
                break;

            case GestureKind.Marquee:
                FinishMarquee(gesture.Start, position);
                break;

            case GestureKind.MoveLabel when gesture.Moved:
                Editor.Commit();
                AfterEdit("Position du libellé de lien modifiée");
                break;

            case GestureKind.MoveEditHandle when gesture.Moved:
                Editor.Commit();
                AfterEdit(Editor.Index.TryGetEdge(gesture.EdgeId, out var edge) && edge.Routing == EdgeRouting.Manhattan
                    ? "Point milieu Manhattan modifié"
                    : "Point milieu de la spline modifié");
                RaiseSelectionChanged();
                break;
        }
    }

    /// <summary>Vrai si un geste capturant la souris est en cours.</summary>
    public bool IsGestureActive => _gesture.Kind != GestureKind.None;

    private void FinishMarquee(Point2D start, Point2D end)
    {
        MarqueeBounds = null;
        var bounds = Rect2D.FromCorners(start, end);
        if (bounds.Width <= 3 && bounds.Height <= 3)
        {
            SelectNode(null);
            return;
        }

        var hits = Editor.Document.Nodes
            .Where(node => bounds.IntersectsWith(new Rect2D(node.X, node.Y, node.Width, node.Height)))
            .ToList();
        var selected = hits
            .SelectMany(node => Editor.GetGroupMembers(node.Id))
            .DistinctBy(node => node.Id)
            .ToList();
        var primary = hits.LastOrDefault() ?? selected.LastOrDefault();
        Selection.SelectNodes(selected.Select(node => node.Id), primary?.Id);
        Status.Message = selected.Count switch
        {
            > 1 => $"{selected.Count} formes sélectionnées",
            1 => "1 forme sélectionnée",
            _ => "Aucune forme dans la sélection"
        };
    }

    private void ConnectTo(DiagramNode node)
    {
        if (_connectionSourceId is not { } sourceId)
        {
            _connectionSourceId = node.Id;
            Status.Message = $"Source : {node.Title}. Cliquez sur une forme cible.";
            return;
        }

        if (sourceId == node.Id)
            return;

        Editor.AddEdge(sourceId, node.Id, NewEdgeDirection, NewEdgeRouting);
        AfterEdit();
        CancelConnection();
        Status.Message = "Lien créé";
    }

    private enum GestureKind
    {
        None,
        MoveNodes,
        Marquee,
        MoveLabel,
        MoveEditHandle
    }

    /// <summary>Geste en cours ; ses points de départ suivent les décalages du canevas.</summary>
    private readonly record struct Gesture(
        GestureKind Kind,
        Point2D Start,
        IReadOnlyDictionary<Guid, Point2D>? NodeStarts = null,
        Guid EdgeId = default,
        double StartAlong = 0,
        double StartPerpendicular = 0,
        bool Moved = false)
    {
        public Gesture Translate(Vector2D shift) => Kind == GestureKind.None
            ? this
            : this with
            {
                Start = Start + shift,
                NodeStarts = NodeStarts?.ToDictionary(pair => pair.Key, pair => pair.Value + shift)
            };
    }
}
