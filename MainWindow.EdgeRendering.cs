using ArchiViewer.Colors;
using ArchiViewer.Fillings;
using ArchiViewer.Shapes;
using Models.Shapes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using PathShape = System.Windows.Shapes.Path;
using PolygonShape = System.Windows.Shapes.Polygon;

namespace ArchiViewer;

public partial class MainWindow
{
    private void RenderDocument()
    {
        NormalizeLayerOrders();
        DiagramCanvas.Children.Clear();
        _nodeElements.Clear();
        _edgeElements.Clear();
        _edgeLabelElements.Clear();
        _edgeControlHandles.Clear();
        _edgeManhattanHandles.Clear();
        _edgeArrowheads.Clear();
        _selectedEdge = null;
        _nodesById.Clear();
        _edgesByNodeId.Clear();
        foreach (var node in _document.Nodes)
        {
            _nodesById.Add(node.Id, node);
            _edgesByNodeId.Add(node.Id, []);
        }

        foreach (var edge in _document.Edges)
            AddEdgeControl(edge);

        foreach (var node in _document.Nodes)
        {
            var element = CreateNodeControl(node);
            DiagramCanvas.Children.Add(element);
            _nodeElements.Add(node.Id, element);
        }
    }

    private void AddEdgeControl(DiagramEdge edge)
    {
        var targets = GetEdgeTargets(edge);
        if (!_nodesById.TryGetValue(edge.SourceId, out var source) || targets.Count == 0)
            return;

        _edgesByNodeId[edge.SourceId].Add(edge);
        foreach (var target in targets)
        {
            if (target.Id != edge.SourceId && !_edgesByNodeId[target.Id].Contains(edge))
                _edgesByNodeId[target.Id].Add(edge);
        }

        var path = new PathShape
        {
            Data = CreateEdgeGeometry(edge, source, targets),
            Stroke = GetLineStyleBrush(edge.StrokeColor, edge.StrokeStyle),
            StrokeDashArray = GetLineDashArray(edge.StrokeStyle),
            StrokeDashCap = PenLineCap.Round,
            StrokeThickness = 2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Tag = edge,
            Cursor = Cursors.Hand
        };
        path.MouseLeftButtonDown += Edge_MouseLeftButtonDown;
        path.ContextMenuOpening += Edge_ContextMenuOpening;
        Panel.SetZIndex(path, GetEdgeLayerZIndex(edge));
        DiagramCanvas.Children.Add(path);
        _edgeElements.Add(edge.Id, path);

        var firstHandle = CreateEdgeControlHandle(edge, 4);
        var secondHandle = CreateEdgeControlHandle(edge, 2);
        _edgeControlHandles.Add(edge.Id, (firstHandle, secondHandle));
        DiagramCanvas.Children.Add(firstHandle);
        DiagramCanvas.Children.Add(secondHandle);
        var manhattanHandle = CreateEdgeControlHandle(edge, 3);
        _edgeManhattanHandles.Add(edge.Id, manhattanHandle);
        DiagramCanvas.Children.Add(manhattanHandle);
        var startArrow = CreateEdgeArrowhead(edge.StrokeColor, edge.StrokeStyle);
        var endArrows = targets.Select(_ => CreateEdgeArrowhead(edge.StrokeColor, edge.StrokeStyle)).ToList();
        _edgeArrowheads.Add(edge.Id, (startArrow, endArrows));
        DiagramCanvas.Children.Add(startArrow);
        foreach (var endArrow in endArrows)
            DiagramCanvas.Children.Add(endArrow);
        UpdateEdgeControl(edge);
    }

    private void RemoveEdgeControl(DiagramEdge edge)
    {
        if (_edgeElements.Remove(edge.Id, out var path))
            DiagramCanvas.Children.Remove(path);
        if (_edgeLabelElements.Remove(edge.Id, out var label))
            DiagramCanvas.Children.Remove(label);
        if (_edgeControlHandles.Remove(edge.Id, out var handles))
        {
            DiagramCanvas.Children.Remove(handles.First);
            DiagramCanvas.Children.Remove(handles.Second);
        }
        if (_edgeManhattanHandles.Remove(edge.Id, out var manhattanHandle))
            DiagramCanvas.Children.Remove(manhattanHandle);
        if (_edgeArrowheads.Remove(edge.Id, out var arrows))
        {
            DiagramCanvas.Children.Remove(arrows.Start);
            foreach (var endArrow in arrows.Ends)
                DiagramCanvas.Children.Remove(endArrow);
        }
        if (_selectedEdge?.Id == edge.Id)
            _selectedEdge = null;
        if (_edgesByNodeId.TryGetValue(edge.SourceId, out var sourceEdges))
            sourceEdges.Remove(edge);
        foreach (var targetId in edge.GetTargetIds())
        {
            if (_edgesByNodeId.TryGetValue(targetId, out var targetEdges))
                targetEdges.Remove(edge);
        }
    }

    private List<DiagramNode> GetEdgeTargets(DiagramEdge edge) =>
        edge.GetTargetIds()
            .Where(_nodesById.ContainsKey)
            .Select(targetId => _nodesById[targetId])
            .ToList();

    private static PathGeometry CreateEdgeGeometry(
        DiagramEdge edge, DiagramNode source, IReadOnlyList<DiagramNode> targets)
    {
        if (targets.Count > 1)
            return CreateMultiTargetEdgeGeometry(edge, source, targets);

        var target = targets[0];
        var start = GetConnectionPoint(source, target);
        var end = GetConnectionPoint(target, source);
        var figure = new PathFigure { StartPoint = start, IsClosed = false, IsFilled = false };
        switch (edge.Routing)
        {
            case EdgeRouting.Manhattan:
                foreach (var point in GetManhattanRoutePoints(edge, start, end).Skip(1))
                    figure.Segments.Add(new LineSegment(point, true));
                break;
            case EdgeRouting.Spline:
                var (control1, control2) = GetSplineRouteControls(edge, source, target, start, end);
                figure.Segments.Add(new BezierSegment(control1, control2, end, true));
                break;
            default:
                figure.Segments.Add(new LineSegment(end, true));
                break;
        }

        return new PathGeometry(new[] { figure });
    }

    private static PathGeometry CreateMultiTargetEdgeGeometry(
        DiagramEdge edge, DiagramNode source, IReadOnlyList<DiagramNode> targets)
    {
        var junction = GetMultiTargetJunction(source, targets);
        var figures = new List<PathFigure>();

        var trunkStart = GetConnectionPoint(source, junction);
        var trunk = new PathFigure { StartPoint = trunkStart, IsClosed = false, IsFilled = false };
        AddMultiTargetRouteSegments(edge, trunk, trunkStart, junction, 0);
        figures.Add(trunk);

        for (var index = 0; index < targets.Count; index++)
        {
            var target = targets[index];
            var end = GetConnectionPoint(target, junction);
            var branch = new PathFigure { StartPoint = junction, IsClosed = false, IsFilled = false };
            AddMultiTargetRouteSegments(edge, branch, junction, end, index + 1);
            figures.Add(branch);
        }

        return new PathGeometry(figures);
    }

    private static void AddMultiTargetRouteSegments(
        DiagramEdge edge, PathFigure figure, Point start, Point end, int branchIndex)
    {
        switch (edge.Routing)
        {
            case EdgeRouting.Manhattan:
                foreach (var point in GetManhattanRoutePoints(edge, start, end).Skip(1))
                    figure.Segments.Add(new LineSegment(point, true));
                break;
            case EdgeRouting.Spline:
                var (control1, control2) = GetMultiTargetSplineControls(start, end, branchIndex);
                figure.Segments.Add(new BezierSegment(control1, control2, end, true));
                break;
            default:
                figure.Segments.Add(new LineSegment(end, true));
                break;
        }
    }

    private static (Point First, Point Second) GetMultiTargetSplineControls(
        Point start, Point end, int branchIndex)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        var bend = branchIndex > 0 && length > 0
            ? Math.Min(36, length * 0.12) * (branchIndex % 2 == 0 ? -1 : 1)
            : 0;
        var normalX = length == 0 ? 0 : -dy / length;
        var normalY = length == 0 ? 0 : dx / length;
        return (
            new Point(start.X + dx / 3 + normalX * bend, start.Y + dy / 3 + normalY * bend),
            new Point(start.X + 2 * dx / 3 + normalX * bend, start.Y + 2 * dy / 3 + normalY * bend));
    }

    private static Point GetSplineControlPoint(
        DiagramEdge edge, DiagramNode source, DiagramNode target, int index, Point start, Point end)
    {
        if (index == 1 && edge.Control1OffsetX is { } firstX && edge.Control1OffsetY is { } firstY)
            return new Point(source.X + source.Width / 2 + firstX, source.Y + source.Height / 2 + firstY);
        if (index == 2 && edge.Control2OffsetX is { } secondX && edge.Control2OffsetY is { } secondY)
            return new Point(target.X + target.Width / 2 + secondX, target.Y + target.Height / 2 + secondY);

        var t = index == 1 ? 1d / 3 : 2d / 3;
        return new Point(start.X + (end.X - start.X) * t, start.Y + (end.Y - start.Y) * t);
    }

    private static Point GetManhattanPoint(DiagramEdge edge, Point start, Point end)
    {
        var midpointX = (start.X + end.X) / 2;
        var midpointY = (start.Y + end.Y) / 2;
        return Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y)
            ? new Point(midpointX, midpointY + (edge.ManhattanPointOffsetY ?? 0))
            : new Point(midpointX + (edge.ManhattanPointOffsetX ?? 0), midpointY);
    }

    private static (Point First, Point Second) GetSplineRouteControls(
        DiagramEdge edge, DiagramNode source, DiagramNode target, Point start, Point end)
    {
        if (edge.SplinePointOffsetX is { } offsetX &&
            edge.SplinePointOffsetY is { } offsetY)
        {
            var oneThird = (end - start) / 3;
            var offset = new Vector(offsetX, offsetY) * (4d / 3);
            return (start + oneThird + offset, start + oneThird * 2 + offset);
        }

        var interpolationPoint1 = GetSplineControlPoint(edge, source, target, 1, start, end);
        var interpolationPoint2 = GetSplineControlPoint(edge, source, target, 2, start, end);
        return GetSplineBezierControls(start, end, interpolationPoint1, interpolationPoint2);
    }

    private static Point GetSplineMidpoint(
        DiagramEdge edge, DiagramNode source, DiagramNode target, Point start, Point end)
    {
        var (control1, control2) = GetSplineRouteControls(edge, source, target, start, end);
        return GetCubicBezierPointAndTangent(start, control1, control2, end, 0.5).Position;
    }

    private static (Point First, Point Second) GetSplineBezierControls(
        Point start, Point end, Point interpolationPoint1, Point interpolationPoint2)
    {
        var first = new Point(
            27 * interpolationPoint1.X - 8 * start.X - end.X,
            27 * interpolationPoint1.Y - 8 * start.Y - end.Y);
        var second = new Point(
            27 * interpolationPoint2.X - start.X - 8 * end.X,
            27 * interpolationPoint2.Y - start.Y - 8 * end.Y);
        return (
            new Point((2 * first.X - second.X) / 18, (2 * first.Y - second.Y) / 18),
            new Point((2 * second.X - first.X) / 18, (2 * second.Y - first.Y) / 18));
    }

    private Ellipse CreateEdgeControlHandle(DiagramEdge edge, int index)
    {
        var handle = new Ellipse
        {
            Width = 12,
            Height = 12,
            Fill = Brushes.White,
            Stroke = GetAccentBrush(),
            StrokeThickness = 2,
            Cursor = Cursors.SizeAll,
            Tag = new EdgeControlHandle(edge, index),
            Visibility = Visibility.Collapsed
        };
        Panel.SetZIndex(handle, ControlLayerZIndex);
        handle.MouseLeftButtonDown += EdgeControl_MouseLeftButtonDown;
        handle.MouseMove += EdgeControl_MouseMove;
        handle.MouseLeftButtonUp += EdgeControl_MouseLeftButtonUp;
        return handle;
    }

    private static PolygonShape CreateEdgeArrowhead(ColorEnum color, LineStyle style) => new()
    {
        Fill = GetLineStyleBrush(color, style),
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed
    };

    private void UpdateEdgeControl(DiagramEdge edge)
    {
        var targets = GetEdgeTargets(edge);
        if (!_edgeElements.TryGetValue(edge.Id, out var path) ||
            !_nodesById.TryGetValue(edge.SourceId, out var source) || targets.Count == 0)
            return;

        var firstTarget = targets[0];
        path.Data = CreateEdgeGeometry(edge, source, targets);
        if (string.IsNullOrWhiteSpace(edge.Label))
        {
            if (_edgeLabelElements.Remove(edge.Id, out var oldLabel))
                DiagramCanvas.Children.Remove(oldLabel);
        }
        else
        {
            if (!_edgeLabelElements.TryGetValue(edge.Id, out var label))
            {
                label = new TextBlock
                {
                    FontFamily = _diagramFontFamily,
                    FontSize = 11,
                    Foreground = GetEdgeLabelBrush(),
                    Padding = new Thickness(4, 2, 4, 2),
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 220,
                    Cursor = Cursors.SizeAll,
                    Tag = edge,
                    ToolTip = "Glisser pour déplacer légèrement le libellé autour du milieu du lien"
                };
                label.SetResourceReference(TextBlock.BackgroundProperty, "ThemeSurfaceBrush");
                label.MouseLeftButtonDown += EdgeLabel_MouseLeftButtonDown;
                label.MouseMove += EdgeLabel_MouseMove;
                label.MouseLeftButtonUp += EdgeLabel_MouseLeftButtonUp;
                Panel.SetZIndex(label, 1);
                DiagramCanvas.Children.Add(label);
                _edgeLabelElements.Add(edge.Id, label);
            }
            else
            {
                label.Foreground = GetEdgeLabelBrush();
            }
            label.FontFamily = _diagramFontFamily;
            label.Text = edge.Label;
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var labelCenter = GetEdgeLabelPosition(edge, source, targets);
            Canvas.SetLeft(label, labelCenter.X - label.DesiredSize.Width / 2);
            Canvas.SetTop(label, labelCenter.Y - label.DesiredSize.Height / 2);
        }

        if (_edgeControlHandles.TryGetValue(edge.Id, out var handles))
        {
            var start = GetConnectionPoint(source, firstTarget);
            var end = GetConnectionPoint(firstTarget, source);
            var midpoint = GetSplineMidpoint(edge, source, firstTarget, start, end);
            Canvas.SetLeft(handles.First, midpoint.X - handles.First.Width / 2);
            Canvas.SetTop(handles.First, midpoint.Y - handles.First.Height / 2);
            var visible = !edge.HasMultipleTargets &&
                          edge.Routing == EdgeRouting.Spline && _selectedEdge?.Id == edge.Id;
            handles.First.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            handles.Second.Visibility = Visibility.Collapsed;
        }

        if (_edgeManhattanHandles.TryGetValue(edge.Id, out var manhattanHandle))
        {
            var start = GetConnectionPoint(source, firstTarget);
            var end = GetConnectionPoint(firstTarget, source);
            var route = GetManhattanRoutePoints(edge, start, end);
            var waypoint = edge.ManhattanBendCount == 1 && route.Length > 2
                ? route[1]
                : GetManhattanPoint(edge, start, end);
            Canvas.SetLeft(manhattanHandle, waypoint.X - manhattanHandle.Width / 2);
            Canvas.SetTop(manhattanHandle, waypoint.Y - manhattanHandle.Height / 2);
            manhattanHandle.Visibility = !edge.HasMultipleTargets &&
                edge.Routing == EdgeRouting.Manhattan && _selectedEdge?.Id == edge.Id
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        if (_edgeArrowheads.TryGetValue(edge.Id, out var arrows))
        {
            while (arrows.Ends.Count < targets.Count)
            {
                var arrow = CreateEdgeArrowhead(edge.StrokeColor, edge.StrokeStyle);
                arrows.Ends.Add(arrow);
                DiagramCanvas.Children.Add(arrow);
            }
            while (arrows.Ends.Count > targets.Count)
            {
                var lastIndex = arrows.Ends.Count - 1;
                DiagramCanvas.Children.Remove(arrows.Ends[lastIndex]);
                arrows.Ends.RemoveAt(lastIndex);
            }

            var start = targets.Count > 1
                ? GetConnectionPoint(source, GetMultiTargetJunction(source, targets))
                : GetConnectionPoint(source, firstTarget);
            var end = GetConnectionPoint(firstTarget, source);
            var firstDirectionPoint = targets.Count > 1
                ? GetMultiTargetArrowTangentPoints(edge, start, GetMultiTargetJunction(source, targets), 0).First
                : GetArrowTangentPoints(edge, source, firstTarget, start, end).First;
            arrows.Start.Points = CreateArrowPoints(start, firstDirectionPoint);
            arrows.Start.Visibility = edge.StrokeStyle != LineStyle.Transparent &&
                edge.Direction == EdgeDirection.Both
                ? Visibility.Visible
                : Visibility.Collapsed;
            for (var index = 0; index < targets.Count; index++)
            {
                var target = targets[index];
                end = GetConnectionPoint(target, targets.Count > 1 ? GetMultiTargetJunction(source, targets) : GetCenter(source));
                var previous = targets.Count > 1
                    ? GetMultiTargetArrowTangentPoints(edge, GetMultiTargetJunction(source, targets), end, index + 1).Last
                    : GetArrowTangentPoints(edge, source, target, start, end).Last;
                arrows.Ends[index].Points = CreateArrowPoints(end, previous);
                arrows.Ends[index].Visibility = edge.StrokeStyle != LineStyle.Transparent &&
                    (edge.Direction is EdgeDirection.Forward or EdgeDirection.Both)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        ApplyEdgeLayerZIndex(edge);
    }

    private static Point GetEdgeLabelPosition(
        DiagramEdge edge, DiagramNode source, IReadOnlyList<DiagramNode> targets)
    {
        var (anchor, tangent) = GetEdgeLabelAnchor(edge, source, targets);
        var perpendicular = new Vector(-tangent.Y, tangent.X);
        return anchor +
               tangent * edge.LabelOffsetAlong +
               perpendicular * edge.LabelOffsetPerpendicular;
    }

    private static (Point Position, Vector Tangent) GetEdgeLabelAnchor(
        DiagramEdge edge, DiagramNode source, IReadOnlyList<DiagramNode> targets)
    {
        if (targets.Count > 1)
        {
            var junction = GetMultiTargetJunction(source, targets);
            var trunkStart = GetConnectionPoint(source, junction);
            var tangent = GetRouteTangentAtEnd(edge, trunkStart, junction, 0);
            return (junction, tangent);
        }

        var target = targets[0];
        var start = GetConnectionPoint(source, target);
        var end = GetConnectionPoint(target, source);
        return edge.Routing switch
        {
            EdgeRouting.Manhattan => GetPolylineMidpoint(GetManhattanRoutePoints(edge, start, end)),
            EdgeRouting.Spline => GetSplineLabelAnchor(edge, source, target, start, end),
            _ => GetPolylineMidpoint([start, end])
        };
    }

    private static Point[] GetManhattanRoutePoints(DiagramEdge edge, Point start, Point end)
    {
        if (edge.ManhattanBendCount == 1)
        {
            var corner = Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y)
                ? new Point(end.X, start.Y)
                : new Point(start.X, end.Y);
            return start == corner || corner == end
                ? [start, end]
                : [start, corner, end];
        }

        var waypoint = GetManhattanPoint(edge, start, end);
        var points = new List<Point> { start };

        void AddPoint(Point point)
        {
            if (points[^1] != point)
                points.Add(point);
        }

        if (Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y))
        {
            AddPoint(new Point(start.X, waypoint.Y));
            AddPoint(new Point(end.X, waypoint.Y));
        }
        else
        {
            AddPoint(new Point(waypoint.X, start.Y));
            AddPoint(new Point(waypoint.X, end.Y));
        }
        AddPoint(end);
        return points.ToArray();
    }

    private static (Point Position, Vector Tangent) GetPolylineMidpoint(IReadOnlyList<Point> points)
    {
        var totalLength = 0d;
        for (var index = 1; index < points.Count; index++)
            totalLength += (points[index] - points[index - 1]).Length;

        if (totalLength < 0.001)
            return (points[0], new Vector(1, 0));

        var remainingLength = totalLength / 2;
        for (var index = 1; index < points.Count; index++)
        {
            var segment = points[index] - points[index - 1];
            var segmentLength = segment.Length;
            if (segmentLength < 0.001)
                continue;

            if (remainingLength <= segmentLength)
            {
                segment /= segmentLength;
                return (points[index - 1] + segment * remainingLength, segment);
            }

            remainingLength -= segmentLength;
        }

        var lastSegment = points[^1] - points[^2];
        lastSegment.Normalize();
        return (points[^1], lastSegment);
    }

    private static (Point Position, Vector Tangent) GetSplineLabelAnchor(
        DiagramEdge edge, DiagramNode source, DiagramNode target, Point start, Point end)
    {
        var (control1, control2) = GetSplineRouteControls(edge, source, target, start, end);
        return GetCubicBezierPointAndTangent(start, control1, control2, end, 0.5);
    }

    private static Vector GetRouteTangentAtEnd(
        DiagramEdge edge, Point start, Point end, int branchIndex)
    {
        Vector tangent;
        switch (edge.Routing)
        {
            case EdgeRouting.Manhattan:
                var points = GetManhattanRoutePoints(edge, start, end);
                tangent = new Vector();
                for (var index = points.Length - 1; index > 0; index--)
                {
                    tangent = points[index] - points[index - 1];
                    if (tangent.LengthSquared >= 0.001)
                        break;
                }
                break;
            case EdgeRouting.Spline:
                var (control1, control2) = GetMultiTargetSplineControls(start, end, branchIndex);
                tangent = end - control2;
                break;
            default:
                tangent = end - start;
                break;
        }

        if (tangent.LengthSquared < 0.001)
            tangent = new Vector(1, 0);
        tangent.Normalize();
        return tangent;
    }

    private static (Point Position, Vector Tangent) GetCubicBezierPointAndTangent(
        Point start, Point control1, Point control2, Point end, double progress)
    {
        var inverse = 1 - progress;
        var position = new Point(
            inverse * inverse * inverse * start.X +
            3 * inverse * inverse * progress * control1.X +
            3 * inverse * progress * progress * control2.X +
            progress * progress * progress * end.X,
            inverse * inverse * inverse * start.Y +
            3 * inverse * inverse * progress * control1.Y +
            3 * inverse * progress * progress * control2.Y +
            progress * progress * progress * end.Y);
        var tangent = new Vector(
            3 * inverse * inverse * (control1.X - start.X) +
            6 * inverse * progress * (control2.X - control1.X) +
            3 * progress * progress * (end.X - control2.X),
            3 * inverse * inverse * (control1.Y - start.Y) +
            6 * inverse * progress * (control2.Y - control1.Y) +
            3 * progress * progress * (end.Y - control2.Y));
        if (tangent.LengthSquared < 0.001)
            tangent = end - start;
        if (tangent.LengthSquared < 0.001)
            tangent = new Vector(1, 0);
        tangent.Normalize();
        return (position, tangent);
    }

    private static Point GetCenter(DiagramNode node) =>
        new(node.X + node.Width / 2, node.Y + node.Height / 2);

    private static Point GetMultiTargetJunction(DiagramNode source, IReadOnlyList<DiagramNode> targets)
    {
        var averageTargetCenter = new Point(
            targets.Average(target => target.X + target.Width / 2),
            targets.Average(target => target.Y + target.Height / 2));
        var sourceBoundary = GetConnectionPoint(source, averageTargetCenter);
        return new Point(
            sourceBoundary.X + (averageTargetCenter.X - sourceBoundary.X) * 0.45,
            sourceBoundary.Y + (averageTargetCenter.Y - sourceBoundary.Y) * 0.45);
    }

    private static (Point First, Point Last) GetMultiTargetArrowTangentPoints(
        DiagramEdge edge, Point start, Point end, int branchIndex)
    {
        if (edge.Routing == EdgeRouting.Manhattan)
            return GetManhattanArrowTangentPoints(edge, start, end);

        if (edge.Routing == EdgeRouting.Spline)
        {
            var (control1, control2) = GetMultiTargetSplineControls(start, end, branchIndex);
            return (control1 != start ? control1 : control2 != start ? control2 : end,
                    control2 != end ? control2 : control1 != end ? control1 : start);
        }

        var midpoint = new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2);
        return (midpoint != start ? midpoint : end, midpoint != end ? midpoint : start);
    }

    private static (Point First, Point Last) GetArrowTangentPoints(
        DiagramEdge edge, DiagramNode source, DiagramNode target, Point start, Point end)
    {
        if (edge.Routing == EdgeRouting.Spline)
        {
            var (control1, control2) = GetSplineRouteControls(edge, source, target, start, end);
            return (control1 != start ? control1 : control2 != start ? control2 : end,
                    control2 != end ? control2 : control1 != end ? control1 : start);
        }

        if (edge.Routing == EdgeRouting.Manhattan)
            return GetManhattanArrowTangentPoints(edge, start, end);

        var midpoint = new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2);
        return (midpoint != start ? midpoint : end, midpoint != end ? midpoint : start);
    }

    private static (Point First, Point Last) GetManhattanArrowTangentPoints(
        DiagramEdge edge, Point start, Point end)
    {
        var points = GetManhattanRoutePoints(edge, start, end);
        var first = end;
        for (var index = 1; index < points.Length; index++)
        {
            if (points[index] == start)
                continue;
            first = points[index];
            break;
        }

        var last = start;
        for (var index = points.Length - 2; index >= 0; index--)
        {
            if (points[index] == end)
                continue;
            last = points[index];
            break;
        }

        return (first, last);
    }

    private static PointCollection CreateArrowPoints(Point tip, Point previous)
    {
        var dx = tip.X - previous.X;
        var dy = tip.Y - previous.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 0.001)
            return new PointCollection([tip, tip, tip]);

        var ux = dx / length;
        var uy = dy / length;
        const double arrowLength = 11;
        const double halfWidth = 5;
        var baseX = tip.X - ux * arrowLength;
        var baseY = tip.Y - uy * arrowLength;
        return new PointCollection(
        [
            tip,
            new Point(baseX - uy * halfWidth, baseY + ux * halfWidth),
            new Point(baseX + uy * halfWidth, baseY - ux * halfWidth)
        ]);
    }

    private void UpdateEdgeSelection()
    {
        foreach (var edge in _document.Edges)
        {
            if (!_edgeElements.TryGetValue(edge.Id, out var path)) continue;
            var selected = _selectedEdge?.Id == edge.Id;
            path.Stroke = GetLineStyleBrush(edge.StrokeColor, edge.StrokeStyle);
            path.StrokeDashArray = GetLineDashArray(edge.StrokeStyle);
            path.StrokeDashCap = PenLineCap.Round;
            path.StrokeThickness = selected ? 3 : 2;
            if (_edgeControlHandles.TryGetValue(edge.Id, out var handles))
            {
                var visible = selected && !edge.HasMultipleTargets && edge.Routing == EdgeRouting.Spline;
                handles.First.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                handles.Second.Visibility = Visibility.Collapsed;
            }
            if (_edgeManhattanHandles.TryGetValue(edge.Id, out var manhattanHandle))
                manhattanHandle.Visibility = selected && !edge.HasMultipleTargets && edge.Routing == EdgeRouting.Manhattan
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            if (_edgeArrowheads.TryGetValue(edge.Id, out var arrows))
            {
                var brush = GetLineStyleBrush(edge.StrokeColor, edge.StrokeStyle);
                arrows.Start.Fill = brush;
                foreach (var endArrow in arrows.Ends)
                    endArrow.Fill = brush;
            }
        }
    }
}
