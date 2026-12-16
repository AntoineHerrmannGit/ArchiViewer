using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Layered.Evaluation;
using ArchiViewer.Layout.Layered.Model;
using ArchiViewer.Layout.Layered.Ordering;
using ArchiViewer.Layout.Layered.Placement;
using ArchiViewer.Layout.Layered.Recording;
using ArchiViewer.Layout.Layered.Ranking;
using ArchiViewer.Layout.Layered.Routing;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Layout.Layered;

/// <summary>
/// « Arbre de dépendances » : moteur conseillé pour les diagrammes de dépendances (solutions .NET, C++…). Les projets
/// sont rangés par étages : en bas ceux qui ne dépendent de rien, chaque projet juste au-dessus de sa dépendance la
/// plus haute, en haut ceux dont personne ne dépend. L’ordre de chaque étage réduit les croisements, les formes ne se
/// chevauchent pas, et chaque lien suit un tracé orthogonal calculé, entre les étages, sans passer sous une forme.
/// Un diagramme qui contient une dépendance circulaire est refusé.
/// </summary>
public sealed partial class LayeredLayoutEngine(IEdgeShapeBuilder edgeShapes, LayeredLayoutOptions options) : ILayoutEngine
{
    public const string EngineId = "arbre";

    /// <summary>Message de refus ; {0} décrit la dépendance circulaire (« A → B → A »).</summary>
    public const string CycleMessage = "le diagramme contient une dépendance circulaire ({0})";

    public string Id => EngineId;

    public string DisplayName => "Arbre de dépendances";

    public bool IsRecommendedFor(DiagramKind kind) => kind == DiagramKind.Dependencies;

    public LayoutResult Compute(
        DiagramDocument document,
        CancellationToken cancellationToken = default,
        IProgress<LayoutProgress>? progress = null,
        LayoutRecording? recording = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (DependencyGraph.FindCycle(document) is { } cycle)
            throw new LayoutException(string.Format(CycleMessage, cycle.Description));

        var graph = LayeredGraph.Build(document, FloorAssignment.Compute(document));
        var nodes = document.Nodes.ToDictionary(node => node.Id);
        var initialX = graph.Vertices
            .Select(vertex => vertex.NodeId is { } id ? nodes[id].X + nodes[id].Width / 2 : double.MaxValue)
            .ToArray();
        var reduction = new CrossingReduction(graph, options);
        var before = LayoutQuality.Measure(document, edgeShapes);
        var initialFaults = Faults(before);

        // Avancement : la recherche des ordres compte pour la première moitié, le tracé des candidats pour la seconde.
        // Enregistrement facultatif : des copies des ordres essayés, sans effet sur le résultat.
        var recorder = recording is null ? null : new OrderRecorder();
        var candidates = reduction.Candidates(initialX, cancellationToken,
            fraction => progress?.Report(new LayoutProgress(fraction / 2, initialFaults)), recorder);

        // Chaque ordre candidat est disposé et tracé ; le tracé final qui croise le moins l’emporte (à égalité, le
        // premier, donc le moins croisé entre étages).
        (List<List<int>> Order, LayerPlacement Placement, QualityMeasure Quality, int Start, RoutedLayout Routed)? best = null;
        for (var index = 0; index < candidates.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            reduction.Use(candidates[index].Order);
            var placement = ColumnPlacement.Compute(graph, HorizontalPlacement.Compute(graph, options), options);
            var routed = Route(document, graph, placement);
            if (best is null || IsBetter(routed.Quality, best.Value.Quality))
                best = (candidates[index].Order, placement, routed.Quality, candidates[index].Start,
                    new RoutedLayout(RetainedStage, routed.Positions, routed.Routes, routed.Quality));
            progress?.Report(new LayoutProgress(0.5 + 0.5 * (index + 1) / candidates.Count, initialFaults, Faults(best.Value.Quality)));
        }

        // Dénouage des points d’attache du tracé retenu : il n’est gardé que s’il est meilleur.
        reduction.Use(best!.Value.Order);
        var (untangled, _) = PortUntangling.Apply(graph, best.Value.Placement, best.Value.Quality,
            placement => Route(document, graph, placement).Quality, IsBetter);
        var (bestPositions, treeRoutes, _, treeQuality) = Route(document, graph, untangled);

        // Tracé automatique du dessin, lien par lien, s’il n’augmente pas le coût (les formes restent en place).
        var edgeIds = document.Edges.Select(edge => edge.Id).ToList();
        var (bestRoutes, after) = AutomaticRouteChoice.Apply(edgeIds, treeRoutes, treeQuality,
            routes => LayoutQuality.Measure(Arrange(document, bestPositions, routes), edgeShapes));
        var bestArranged = Arrange(document, bestPositions, bestRoutes);
        var report = new LayoutReport(
            !SameLayout(document, bestArranged),
            before.Crossings, after.Crossings, after.Overlaps, after.EdgesThroughShapes,
            before.Overlaps, before.EdgesThroughShapes);
        var result = new LayoutResult(bestPositions, report, bestRoutes);
        if (recorder is null)
            return result;
        RoutedLayout[] finish =
        [
            best.Value.Routed,
            new(UntangledStage, bestPositions, treeRoutes, treeQuality),
            new(ResultStage, bestPositions, bestRoutes, after),
        ];
        return result with
        {
            Trace = BuildTrace(document, graph, reduction, recorder, before, best.Value.Start, finish, recording!, cancellationToken),
        };
    }

    /// <summary>
    /// Positions des formes et tracés des liens pour un placement horizontal, puis la copie du document ainsi disposée
    /// et sa qualité exacte.
    /// </summary>
    private (Dictionary<Guid, Point2D> Positions, IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>> Routes, DiagramDocument Arranged, QualityMeasure Quality)
        Route(DiagramDocument document, LayeredGraph graph, LayerPlacement placement)
    {
        var centers = placement.Centers;
        var router = new ChannelRouter(graph, placement, options);
        var routes = router.Route();

        var positions = new Dictionary<Guid, Point2D>();
        for (var index = 0; index < graph.Vertices.Count; index++)
        {
            var vertex = graph.Vertices[index];
            if (vertex.NodeId is { } id)
                positions[id] = new Point2D(centers[index] - vertex.Width / 2, router.RankTops[vertex.Rank]);
        }
        var arranged = Arrange(document, positions, routes);
        return (positions, routes, arranged, LayoutQuality.Measure(arranged, edgeShapes));
    }

    private static LayoutFaults Faults(QualityMeasure quality) =>
        new(quality.Overlaps, quality.EdgesThroughShapes, quality.Crossings);

    private static bool IsBetter(QualityMeasure candidate, QualityMeasure current) =>
        (candidate.Overlaps + candidate.EdgesThroughShapes, candidate.Crossings)
            .CompareTo((current.Overlaps + current.EdgesThroughShapes, current.Crossings)) < 0;

    /// <summary>Copie du document avec la disposition calculée, telle que l’éditeur l’appliquera.</summary>
    internal static DiagramDocument Arrange(
        DiagramDocument document, IReadOnlyDictionary<Guid, Point2D> positions, IReadOnlyDictionary<Guid, IReadOnlyList<Point2D>> routes)
    {
        var copy = document.Clone();
        foreach (var node in copy.Nodes)
        {
            if (positions.TryGetValue(node.Id, out var position))
                (node.X, node.Y) = (position.X, position.Y);
        }
        foreach (var edge in copy.Edges)
        {
            edge.ResetRoute();
            if (routes.TryGetValue(edge.Id, out var route))
            {
                edge.Routing = EdgeRouting.Manhattan;
                edge.Waypoints = route.Select(point => new DiagramPoint(point.X, point.Y)).ToList();
            }
        }
        return copy;
    }

    private static bool SameLayout(DiagramDocument first, DiagramDocument second) =>
        first.Nodes.Zip(second.Nodes).All(pair => Close(pair.First.X, pair.Second.X) && Close(pair.First.Y, pair.Second.Y)) &&
        first.Edges.Zip(second.Edges).All(pair =>
            pair.First.Routing == pair.Second.Routing &&
            pair.First.Waypoints.Count == pair.Second.Waypoints.Count &&
            pair.First.Waypoints.Zip(pair.Second.Waypoints).All(points =>
                Close(points.First.X, points.Second.X) && Close(points.First.Y, points.Second.Y)));

    private static bool Close(double first, double second) => Math.Abs(first - second) < 0.5;
}
