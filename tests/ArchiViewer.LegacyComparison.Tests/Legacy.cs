using System.Reflection;
using System.Windows;
using System.Windows.Media;
using LegacyEdge = Models.Shapes.DiagramEdge;
using LegacyNode = Models.Shapes.DiagramNode;
using LegacyWindow = ArchiViewer.MainWindow;

namespace ArchiViewer.LegacyComparison.Tests;

/// <summary>Accès par réflexion aux calculs privés de l’ancienne fenêtre principale.</summary>
internal static class Legacy
{
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;

    private static MethodInfo Method(string name, params Type[] parameters) =>
        typeof(LegacyWindow).GetMethod(name, StaticPrivate, parameters)
        ?? throw new MissingMethodException(nameof(LegacyWindow), name);

    private static T Call<T>(string name, Type[] parameters, params object?[] arguments) =>
        (T)Method(name, parameters).Invoke(null, arguments)!;

    public static PathGeometry CreateEdgeGeometry(LegacyEdge edge, LegacyNode source, IReadOnlyList<LegacyNode> targets) =>
        Call<PathGeometry>("CreateEdgeGeometry", [typeof(LegacyEdge), typeof(LegacyNode), typeof(IReadOnlyList<LegacyNode>)], edge, source, targets);

    public static Point GetEdgeLabelPosition(LegacyEdge edge, LegacyNode source, IReadOnlyList<LegacyNode> targets) =>
        Call<Point>("GetEdgeLabelPosition", [typeof(LegacyEdge), typeof(LegacyNode), typeof(IReadOnlyList<LegacyNode>)], edge, source, targets);

    public static (Point Position, Vector Tangent) GetEdgeLabelAnchor(LegacyEdge edge, LegacyNode source, IReadOnlyList<LegacyNode> targets) =>
        Call<(Point, Vector)>("GetEdgeLabelAnchor", [typeof(LegacyEdge), typeof(LegacyNode), typeof(IReadOnlyList<LegacyNode>)], edge, source, targets);

    public static Point GetConnectionPoint(LegacyNode node, Point other) =>
        Call<Point>("GetConnectionPoint", [typeof(LegacyNode), typeof(Point)], node, other);

    public static Point GetConnectionPoint(LegacyNode node, LegacyNode other) =>
        Call<Point>("GetConnectionPoint", [typeof(LegacyNode), typeof(LegacyNode)], node, other);

    public static Point GetCenter(LegacyNode node) => Call<Point>("GetCenter", [typeof(LegacyNode)], node);

    public static Point GetMultiTargetJunction(LegacyNode source, IReadOnlyList<LegacyNode> targets) =>
        Call<Point>("GetMultiTargetJunction", [typeof(LegacyNode), typeof(IReadOnlyList<LegacyNode>)], source, targets);

    public static (Point First, Point Last) GetArrowTangentPoints(LegacyEdge edge, LegacyNode source, LegacyNode target, Point start, Point end) =>
        Call<(Point, Point)>("GetArrowTangentPoints", [typeof(LegacyEdge), typeof(LegacyNode), typeof(LegacyNode), typeof(Point), typeof(Point)], edge, source, target, start, end);

    public static (Point First, Point Last) GetMultiTargetArrowTangentPoints(LegacyEdge edge, Point start, Point end, int branchIndex) =>
        Call<(Point, Point)>("GetMultiTargetArrowTangentPoints", [typeof(LegacyEdge), typeof(Point), typeof(Point), typeof(int)], edge, start, end, branchIndex);

    public static PointCollection CreateArrowPoints(Point tip, Point previous) =>
        Call<PointCollection>("CreateArrowPoints", [typeof(Point), typeof(Point)], tip, previous);

    public static Point GetSplineMidpoint(LegacyEdge edge, LegacyNode source, LegacyNode target, Point start, Point end) =>
        Call<Point>("GetSplineMidpoint", [typeof(LegacyEdge), typeof(LegacyNode), typeof(LegacyNode), typeof(Point), typeof(Point)], edge, source, target, start, end);

    public static Point[] GetManhattanRoutePoints(LegacyEdge edge, Point start, Point end) =>
        Call<Point[]>("GetManhattanRoutePoints", [typeof(LegacyEdge), typeof(Point), typeof(Point)], edge, start, end);

    public static Point GetManhattanPoint(LegacyEdge edge, Point start, Point end) =>
        Call<Point>("GetManhattanPoint", [typeof(LegacyEdge), typeof(Point), typeof(Point)], edge, start, end);

    public static System.Windows.Media.Geometry CreateDiamondGeometry(double width, double height) =>
        Call<System.Windows.Media.Geometry>("CreateDiamondGeometry", [typeof(double), typeof(double)], width, height);

    /// <summary>
    /// Flèches telles que calculées dans l’ancien UpdateEdgeControl (code recopié tel quel,
    /// car la méthode d’instance n’est pas appelable sans fenêtre).
    /// </summary>
    public static (PointCollection Start, List<PointCollection> Ends) ComputeArrows(
        LegacyEdge edge, LegacyNode source, List<LegacyNode> targets)
    {
        var firstTarget = targets[0];
        var start = targets.Count > 1
            ? GetConnectionPoint(source, GetMultiTargetJunction(source, targets))
            : GetConnectionPoint(source, firstTarget);
        var end = GetConnectionPoint(firstTarget, source);
        var firstDirectionPoint = targets.Count > 1
            ? GetMultiTargetArrowTangentPoints(edge, start, GetMultiTargetJunction(source, targets), 0).First
            : GetArrowTangentPoints(edge, source, firstTarget, start, end).First;
        var startArrow = CreateArrowPoints(start, firstDirectionPoint);
        var ends = new List<PointCollection>();
        for (var index = 0; index < targets.Count; index++)
        {
            var target = targets[index];
            end = GetConnectionPoint(target, targets.Count > 1 ? GetMultiTargetJunction(source, targets) : GetCenter(source));
            var previous = targets.Count > 1
                ? GetMultiTargetArrowTangentPoints(edge, GetMultiTargetJunction(source, targets), end, index + 1).Last
                : GetArrowTangentPoints(edge, source, target, start, end).Last;
            ends.Add(CreateArrowPoints(end, previous));
        }
        return (startArrow, ends);
    }

    /// <summary>Poignée d’édition telle que positionnée dans l’ancien UpdateEdgeControl.</summary>
    public static Point ComputeEditHandle(LegacyEdge edge, LegacyNode source, LegacyNode target)
    {
        var start = GetConnectionPoint(source, target);
        var end = GetConnectionPoint(target, source);
        if (edge.Routing == ArchiViewer.Shapes.EdgeRouting.Spline)
            return GetSplineMidpoint(edge, source, target, start, end);

        var route = GetManhattanRoutePoints(edge, start, end);
        return edge.ManhattanBendCount == 1 && route.Length > 2 ? route[1] : GetManhattanPoint(edge, start, end);
    }
}
