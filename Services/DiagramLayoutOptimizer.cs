using Models.Shapes;
using ArchiViewer.Shapes;
using System.Windows;

namespace ArchiViewer.Services;

internal sealed class DiagramLayoutOptimizer
{
    private const double HorizontalSpacing = 120;
    private const double VerticalSpacing = 64;
    private const int BarycenterPasses = 12;

    public IReadOnlyDictionary<Guid, Point> Optimize(DiagramDocument document)
    {
        var nodes = document.Nodes;
        if (nodes.Count == 0)
            return new Dictionary<Guid, Point>();

        var nodeById = nodes.ToDictionary(node => node.Id);
        var arcs = document.Edges
            .SelectMany(edge => edge.GetTargetIds()
                .Where(nodeById.ContainsKey)
                .Select(targetId => (edge.SourceId, TargetId: targetId)))
            .Distinct()
            .ToArray();
        var outgoing = nodes.ToDictionary(node => node.Id, _ => new List<Guid>());
        var incoming = nodes.ToDictionary(node => node.Id, _ => new List<Guid>());
        foreach (var (sourceId, targetId) in arcs)
        {
            if (!outgoing[sourceId].Contains(targetId))
                outgoing[sourceId].Add(targetId);
            if (!incoming[targetId].Contains(sourceId))
                incoming[targetId].Add(sourceId);
        }

        var componentByNode = FindStronglyConnectedComponents(nodes, outgoing, out var componentCount);
        var componentOutgoing = Enumerable.Range(0, componentCount)
            .ToDictionary(component => component, _ => new HashSet<int>());
        var componentIndegree = Enumerable.Range(0, componentCount)
            .ToDictionary(component => component, _ => 0);
        foreach (var (sourceId, targetId) in arcs)
        {
            var sourceComponent = componentByNode[sourceId];
            var targetComponent = componentByNode[targetId];
            if (sourceComponent != targetComponent &&
                componentOutgoing[sourceComponent].Add(targetComponent))
                componentIndegree[targetComponent]++;
        }

        var ready = new SortedSet<int>(
            componentIndegree.Where(pair => pair.Value == 0).Select(pair => pair.Key));
        var componentRanks = Enumerable.Repeat(0, componentCount).ToArray();
        while (ready.Count > 0)
        {
            var component = ready.Min;
            ready.Remove(component);
            foreach (var target in componentOutgoing[component].Order())
            {
                componentRanks[target] = Math.Max(componentRanks[target], componentRanks[component] + 1);
                if (--componentIndegree[target] == 0)
                    ready.Add(target);
            }
        }

        var nodeRanks = nodes.ToDictionary(node => node.Id, node => componentRanks[componentByNode[node.Id]]);
        var maximumRank = nodeRanks.Values.Max();
        var layers = Enumerable.Range(0, maximumRank + 1)
            .Select(rank => nodes
                .Where(node => nodeRanks[node.Id] == rank)
                .OrderBy(node => node.Y)
                .ThenBy(node => node.X)
                .ThenBy(node => node.Id)
                .Select(node => node.Id)
                .ToList())
            .ToArray();
        var nodeOrder = new Dictionary<Guid, int>();
        UpdateNodeOrder(layers, nodeOrder);
        var bestOrder = CloneLayers(layers);
        var bestCrossings = CountCrossings(arcs, nodeRanks, nodeOrder);
        var bestPositions = PlaceNodes(nodes, bestOrder);
        var bestGeometricCrossings = CountGeometricCrossings(
            document.Edges, nodeById, bestPositions);
        var bestNodeIntersections = CountNodeIntersections(
            document.Edges, nodeById, bestPositions);

        for (var pass = 0; pass < BarycenterPasses; pass++)
        {
            for (var rank = 1; rank < layers.Length; rank++)
            {
                ReorderLayer(layers[rank], incoming, nodeRanks, nodeOrder, rank, predecessors: true);
                UpdateNodeOrder(layers, nodeOrder);
            }

            for (var rank = layers.Length - 2; rank >= 0; rank--)
            {
                ReorderLayer(layers[rank], outgoing, nodeRanks, nodeOrder, rank, predecessors: false);
                UpdateNodeOrder(layers, nodeOrder);
            }

            var crossings = CountCrossings(arcs, nodeRanks, nodeOrder);
            var positions = PlaceNodes(nodes, layers);
            var nodeIntersections = CountNodeIntersections(document.Edges, nodeById, positions);
            var geometricCrossings = CountGeometricCrossings(document.Edges, nodeById, positions);
            if (IsBetterLayout(
                    nodeIntersections, geometricCrossings, crossings,
                    bestNodeIntersections, bestGeometricCrossings, bestCrossings))
            {
                bestCrossings = crossings;
                bestGeometricCrossings = geometricCrossings;
                bestNodeIntersections = nodeIntersections;
                bestOrder = CloneLayers(layers);
                bestPositions = positions;
            }
        }

        return bestPositions;
    }

    private static bool IsBetterLayout(
        int nodeIntersections,
        long geometricCrossings,
        long structuralCrossings,
        int bestNodeIntersections,
        long bestGeometricCrossings,
        long bestStructuralCrossings) =>
        nodeIntersections < bestNodeIntersections ||
        nodeIntersections == bestNodeIntersections &&
        (geometricCrossings < bestGeometricCrossings ||
         geometricCrossings == bestGeometricCrossings &&
         structuralCrossings < bestStructuralCrossings);

    private static int CountNodeIntersections(
        IReadOnlyList<DiagramEdge> edges,
        IReadOnlyDictionary<Guid, DiagramNode> nodeById,
        IReadOnlyDictionary<Guid, Point> positions)
    {
        var intersections = 0;
        foreach (var arc in BuildRoutedArcs(edges, nodeById, positions))
        {
            foreach (var segment in GetSegments(arc.Points))
            {
                foreach (var obstacle in nodeById.Values)
                {
                    if (obstacle.Id == arc.SourceId || obstacle.Id == arc.TargetId)
                        continue;

                    var position = positions[obstacle.Id];
                    if (SegmentIntersectsRectangle(
                            segment.Start,
                            segment.End,
                            position.X,
                            position.Y,
                            position.X + obstacle.Width,
                            position.Y + obstacle.Height))
                        intersections++;
                }
            }
        }

        return intersections;
    }

    private static long CountGeometricCrossings(
        IReadOnlyList<DiagramEdge> edges,
        IReadOnlyDictionary<Guid, DiagramNode> nodeById,
        IReadOnlyDictionary<Guid, Point> positions)
    {
        var arcs = BuildRoutedArcs(edges, nodeById, positions);
        var crossings = 0L;
        for (var firstIndex = 0; firstIndex < arcs.Count; firstIndex++)
        {
            var first = arcs[firstIndex];
            for (var secondIndex = firstIndex + 1; secondIndex < arcs.Count; secondIndex++)
            {
                var second = arcs[secondIndex];
                if (first.SourceId == second.SourceId ||
                    first.SourceId == second.TargetId ||
                    first.TargetId == second.SourceId ||
                    first.TargetId == second.TargetId)
                    continue;

                foreach (var firstSegment in GetSegments(first.Points))
                {
                    foreach (var secondSegment in GetSegments(second.Points))
                    {
                        if (SegmentsCross(firstSegment.Start, firstSegment.End,
                                secondSegment.Start, secondSegment.End))
                            crossings++;
                    }
                }
            }
        }

        return crossings;
    }

    private static List<RoutedArc> BuildRoutedArcs(
        IReadOnlyList<DiagramEdge> edges,
        IReadOnlyDictionary<Guid, DiagramNode> nodeById,
        IReadOnlyDictionary<Guid, Point> positions)
    {
        var arcs = new List<RoutedArc>();
        foreach (var edge in edges)
        {
            if (!nodeById.TryGetValue(edge.SourceId, out var source))
                continue;

            foreach (var targetId in edge.GetTargetIds())
            {
                if (!nodeById.TryGetValue(targetId, out var target))
                    continue;

                var start = GetConnectionPoint(source, positions[source.Id], target, positions[target.Id]);
                var end = GetConnectionPoint(target, positions[target.Id], source, positions[source.Id]);
                IReadOnlyList<Point> route = edge.Routing == EdgeRouting.Manhattan
                    ? GetManhattanRoute(edge, start, end)
                    : [start, end];
                arcs.Add(new RoutedArc(edge.SourceId, targetId, route));
            }
        }

        return arcs;
    }

    private static IEnumerable<(Point Start, Point End)> GetSegments(IReadOnlyList<Point> points)
    {
        for (var index = 1; index < points.Count; index++)
        {
            if (points[index] != points[index - 1])
                yield return (points[index - 1], points[index]);
        }
    }

    private static Point GetConnectionPoint(
        DiagramNode node, Point nodePosition, DiagramNode other, Point otherPosition)
    {
        var centerX = nodePosition.X + node.Width / 2;
        var centerY = nodePosition.Y + node.Height / 2;
        var dx = otherPosition.X + other.Width / 2 - centerX;
        var dy = otherPosition.Y + other.Height / 2 - centerY;
        if (dx == 0 && dy == 0)
            return new Point(centerX, centerY);

        var scaleX = dx == 0 ? double.PositiveInfinity : node.Width / 2 / Math.Abs(dx);
        var scaleY = dy == 0 ? double.PositiveInfinity : node.Height / 2 / Math.Abs(dy);
        var scale = Math.Min(scaleX, scaleY);
        return new Point(centerX + dx * scale, centerY + dy * scale);
    }

    private static IReadOnlyList<Point> GetManhattanRoute(DiagramEdge edge, Point start, Point end)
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

        var midpointX = (start.X + end.X) / 2;
        var midpointY = (start.Y + end.Y) / 2;
        var points = new List<Point> { start };

        void Add(Point point)
        {
            if (points[^1] != point)
                points.Add(point);
        }

        if (Math.Abs(end.X - start.X) >= Math.Abs(end.Y - start.Y))
        {
            Add(new Point(start.X, midpointY));
            Add(new Point(end.X, midpointY));
        }
        else
        {
            Add(new Point(midpointX, start.Y));
            Add(new Point(midpointX, end.Y));
        }
        Add(end);
        return points;
    }

    private static bool SegmentsCross(Point a, Point b, Point c, Point d)
    {
        var first = Cross(b - a, c - a);
        var second = Cross(b - a, d - a);
        var third = Cross(d - c, a - c);
        var fourth = Cross(d - c, b - c);
        return first * second < 0 && third * fourth < 0;
    }

    private static double Cross(Vector first, Vector second) =>
        first.X * second.Y - first.Y * second.X;

    private static bool SegmentIntersectsRectangle(
        Point start, Point end, double left, double top, double right, double bottom)
    {
        var deltaX = end.X - start.X;
        var deltaY = end.Y - start.Y;
        var minimum = 0d;
        var maximum = 1d;
        return Clip(-deltaX, start.X - left, ref minimum, ref maximum) &&
               Clip(deltaX, right - start.X, ref minimum, ref maximum) &&
               Clip(-deltaY, start.Y - top, ref minimum, ref maximum) &&
               Clip(deltaY, bottom - start.Y, ref minimum, ref maximum);
    }

    private static bool Clip(double direction, double distance, ref double minimum, ref double maximum)
    {
        if (direction == 0)
            return distance >= 0;

        var ratio = distance / direction;
        if (direction < 0)
        {
            if (ratio > maximum)
                return false;
            minimum = Math.Max(minimum, ratio);
        }
        else
        {
            if (ratio < minimum)
                return false;
            maximum = Math.Min(maximum, ratio);
        }

        return true;
    }

    private static Dictionary<Guid, int> FindStronglyConnectedComponents(
        IReadOnlyList<DiagramNode> nodes,
        IReadOnlyDictionary<Guid, List<Guid>> outgoing,
        out int componentCount)
    {
        var indexes = new Dictionary<Guid, int>();
        var lowLinks = new Dictionary<Guid, int>();
        var onStack = new HashSet<Guid>();
        var stack = new Stack<Guid>();
        var componentByNode = new Dictionary<Guid, int>();
        var nextIndex = 0;
        var nextComponent = 0;

        void Visit(Guid nodeId)
        {
            indexes[nodeId] = nextIndex;
            lowLinks[nodeId] = nextIndex;
            nextIndex++;
            stack.Push(nodeId);
            onStack.Add(nodeId);

            foreach (var targetId in outgoing[nodeId])
            {
                if (!indexes.ContainsKey(targetId))
                {
                    Visit(targetId);
                    lowLinks[nodeId] = Math.Min(lowLinks[nodeId], lowLinks[targetId]);
                }
                else if (onStack.Contains(targetId))
                {
                    lowLinks[nodeId] = Math.Min(lowLinks[nodeId], indexes[targetId]);
                }
            }

            if (lowLinks[nodeId] != indexes[nodeId])
                return;

            while (true)
            {
                var memberId = stack.Pop();
                onStack.Remove(memberId);
                componentByNode[memberId] = nextComponent;
                if (memberId == nodeId)
                    break;
            }
            nextComponent++;
        }

        foreach (var node in nodes.OrderBy(node => node.Y).ThenBy(node => node.X))
        {
            if (!indexes.ContainsKey(node.Id))
                Visit(node.Id);
        }

        componentCount = nextComponent;
        return componentByNode;
    }

    private static void ReorderLayer(
        List<Guid> layer,
        IReadOnlyDictionary<Guid, List<Guid>> neighbors,
        IReadOnlyDictionary<Guid, int> ranks,
        IReadOnlyDictionary<Guid, int> order,
        int rank,
        bool predecessors)
    {
        var currentOrder = layer.Select((nodeId, index) => (nodeId, index))
            .ToDictionary(item => item.nodeId, item => item.index);
        var scores = new Dictionary<Guid, double>();
        foreach (var nodeId in layer)
        {
            var neighborOrder = neighbors[nodeId]
                .Where(neighborId => predecessors
                    ? ranks[neighborId] < rank
                    : ranks[neighborId] > rank)
                .Where(order.ContainsKey)
                .Select(neighborId => (double)order[neighborId])
                .ToArray();
            scores[nodeId] = neighborOrder.Length == 0
                ? currentOrder[nodeId]
                : neighborOrder.Average();
        }

        layer.Sort((first, second) =>
        {
            var scoreComparison = scores[first].CompareTo(scores[second]);
            return scoreComparison != 0
                ? scoreComparison
                : currentOrder[first].CompareTo(currentOrder[second]);
        });
    }

    private static long CountCrossings(
        IReadOnlyList<(Guid SourceId, Guid TargetId)> arcs,
        IReadOnlyDictionary<Guid, int> ranks,
        IReadOnlyDictionary<Guid, int> order)
    {
        var crossings = 0L;
        foreach (var group in arcs
                     .Where(arc => ranks[arc.SourceId] != ranks[arc.TargetId])
                     .GroupBy(arc => (SourceRank: ranks[arc.SourceId], TargetRank: ranks[arc.TargetId])))
        {
            var edges = group.ToArray();
            for (var firstIndex = 0; firstIndex < edges.Length; firstIndex++)
            {
                for (var secondIndex = firstIndex + 1; secondIndex < edges.Length; secondIndex++)
                {
                    var first = edges[firstIndex];
                    var second = edges[secondIndex];
                    if (first.SourceId == second.SourceId || first.TargetId == second.TargetId)
                        continue;

                    var sourceOrder = order[first.SourceId] - order[second.SourceId];
                    var targetOrder = order[first.TargetId] - order[second.TargetId];
                    if ((long)sourceOrder * targetOrder < 0)
                        crossings++;
                }
            }
        }

        return crossings;
    }

    private static IReadOnlyDictionary<Guid, Point> PlaceNodes(
        IReadOnlyList<DiagramNode> nodes,
        IReadOnlyList<List<Guid>> layers)
    {
        var nodeById = nodes.ToDictionary(node => node.Id);
        var layerHeights = layers
            .Select(layer => layer.Sum(nodeId => nodeById[nodeId].Height) +
                             Math.Max(0, layer.Count - 1) * VerticalSpacing)
            .ToArray();
        var maximumHeight = layerHeights.Max();
        var left = nodes.Min(node => node.X);
        var top = nodes.Min(node => node.Y);
        var positions = new Dictionary<Guid, Point>(nodes.Count);
        var x = left;

        for (var rank = 0; rank < layers.Count; rank++)
        {
            var layer = layers[rank];
            var y = top + (maximumHeight - layerHeights[rank]) / 2;
            foreach (var nodeId in layer)
            {
                var node = nodeById[nodeId];
                positions[nodeId] = new Point(x, y);
                y += node.Height + VerticalSpacing;
            }

            x += layer.Max(nodeId => nodeById[nodeId].Width) + HorizontalSpacing;
        }

        return positions;
    }

    private static void UpdateNodeOrder(
        IReadOnlyList<List<Guid>> layers,
        IDictionary<Guid, int> order)
    {
        for (var rank = 0; rank < layers.Count; rank++)
        {
            for (var index = 0; index < layers[rank].Count; index++)
                order[layers[rank][index]] = index;
        }
    }

    private static List<List<Guid>> CloneLayers(IReadOnlyList<List<Guid>> layers) =>
        layers.Select(layer => layer.ToList()).ToList();

    private readonly record struct RoutedArc(Guid SourceId, Guid TargetId, IReadOnlyList<Point> Points);
}
