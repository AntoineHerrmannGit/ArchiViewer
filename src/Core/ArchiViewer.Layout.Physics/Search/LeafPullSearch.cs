using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Recording;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Passe de finition : une forme reliée à une seule autre (une « feuille ») et placée loin d’elle est rapprochée, pour
/// que son lien soit court et le diagramme plus lisible. Les feuilles sont traitées de la plus éloignée à la plus
/// proche ; pour chacune, des places au bord de sa voisine sont essayées, dans la même direction d’abord, puis les
/// directions de plus en plus éloignées, à un écart de bord à bord de plus en plus grand
/// (<see cref="PhysicsLayoutOptions.LeafGaps"/>, place du libellé du lien comprise). La première place qui raccourcit
/// le lien d’au moins <see cref="PhysicsLayoutOptions.LeafMinimumGain"/> est gardée si elle n’ajoute ni chevauchement,
/// ni lien sous une forme, ni croisement (visible ou non), ni lien trop près d’une forme, et si le coût pondéré hors
/// déplacement (espacement, groupes, familles) ne monte pas de plus de <see cref="PhysicsLayoutOptions.LeafCostPerPixel"/>
/// par pixel gagné, ni de plus de <see cref="PhysicsLayoutOptions.LeafMaximumCostRise"/> : un peu moins d’espace autour
/// de la forme est accepté, jamais l’entrée dans un autre groupe. Aucune simulation : seule la feuille (et ses
/// satellites) bouge.
/// </summary>
internal static class LeafPullSearch
{
    /// <summary>Place laissée de chaque côté du libellé d’un lien, entre lui et les deux formes.</summary>
    private const double LabelMargin = 24;

    /// <summary>Directions essayées autour de la voisine, en plus de la direction actuelle.</summary>
    private static readonly Point2D[] Directions = Enumerable.Range(0, 16)
        .Select(step => step * Math.PI / 8)
        .Select(angle => new Point2D(Math.Cos(angle), Math.Sin(angle)))
        .ToArray();

    /// <summary>Applique la passe au modèle ; renvoie la note (avec <paramref name="options"/>) à la fin.</summary>
    public static LayoutScore Apply(
        LayoutModel model, LayoutScore current, Func<PhysicsLayoutOptions, LayoutEvaluator> evaluator,
        PhysicsLayoutOptions options, CancellationToken cancellationToken, TrackRecorder? recorder = null)
    {
        // Le déplacement de la feuille ne compte pas : elle s’éloigne de sa place de départ pour se rapprocher.
        var judged = options with { DisplacementWeight = 0 };
        var start = evaluator(judged);
        var startRoutes = start.BuildRoutes();
        var reference = start.Evaluate(startRoutes);
        var visible = start.CountVisibleCrossings(startRoutes);
        var near = start.FindEdgesNearShapes(startRoutes).Count;
        var evaluations = 0;
        var moved = false;

        foreach (var (leaf, neighbor) in Leaves(model, options).OrderByDescending(pair => Gap(model, pair.Leaf, pair.Neighbor)))
        {
            var gap = Gap(model, leaf, neighbor);
            foreach (var target in Targets(model, options, leaf, neighbor))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (evaluations >= options.MaximumLeafEvaluations)
                    return Final(model, current, evaluator, options, moved);

                var snapshot = model.Snapshot();
                model.MoveBodyTo(leaf, target.X, target.Y);
                model.SyncSatellites();
                var gain = gap - Gap(model, leaf, neighbor);
                if (gain < options.LeafMinimumGain)
                {
                    model.Restore(snapshot);
                    continue;
                }
                evaluations++;
                recorder?.Advance(1);

                var trial = evaluator(judged);
                var routes = trial.BuildRoutes();
                var score = trial.Evaluate(routes);
                if (score.Overlaps <= reference.Overlaps && score.EdgesThroughShapes <= reference.EdgesThroughShapes &&
                    score.Crossings <= reference.Crossings && score.Weighted <= reference.Weighted + Math.Min(gain * options.LeafCostPerPixel, options.LeafMaximumCostRise) + LayoutScore.Tolerance &&
                    trial.CountVisibleCrossings(routes) is var trialVisible && trialVisible <= visible &&
                    trial.FindEdgesNearShapes(routes).Count is var trialNear && trialNear <= near)
                {
                    reference = score;
                    visible = trialVisible;
                    near = trialNear;
                    moved = true;
                    recorder?.Record(model, RecordedStages.LeafPull, evaluator(options).Evaluate());
                    break;
                }
                model.Restore(snapshot);
            }
        }
        return Final(model, current, evaluator, options, moved);
    }

    private static LayoutScore Final(
        LayoutModel model, LayoutScore current, Func<PhysicsLayoutOptions, LayoutEvaluator> evaluator,
        PhysicsLayoutOptions options, bool moved) =>
        moved ? evaluator(options).Evaluate() : current;

    /// <summary>
    /// Feuilles éloignées : corps mobiles reliés à un seul autre corps, à plus de
    /// <see cref="PhysicsLayoutOptions.LinkRestLength"/> de lui. Une feuille d’un groupe n’est rapprochée que d’une
    /// voisine du même groupe (sinon elle quitterait son groupe).
    /// </summary>
    internal static IEnumerable<(int Leaf, int Neighbor)> Leaves(LayoutModel model, PhysicsLayoutOptions options)
    {
        foreach (var body in model.Movers)
        {
            var neighbors = model.MoverNeighbors(body);
            if (neighbors.Count != 1)
                continue;
            var neighbor = neighbors[0];
            if (model.GroupIndex[body] >= 0 && model.GroupIndex[body] != model.GroupIndex[neighbor])
                continue;
            if (Gap(model, body, neighbor) > options.LinkRestLength)
                yield return (body, neighbor);
        }
    }

    /// <summary>Écart de bord à bord entre deux formes (0 si elles se touchent).</summary>
    internal static double Gap(LayoutModel model, int first, int second)
    {
        var dx = Math.Max(0, Math.Abs(model.CenterX[first] - model.CenterX[second]) - (model.Width[first] + model.Width[second]) / 2);
        var dy = Math.Max(0, Math.Abs(model.CenterY[first] - model.CenterY[second]) - (model.Height[first] + model.Height[second]) / 2);
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>
    /// Centres essayés pour la feuille : par direction (l’actuelle, puis seize directions de la plus proche à la
    /// plus éloignée), à chaque écart de <see cref="PhysicsLayoutOptions.LeafGaps"/>, du plus court au plus long.
    /// </summary>
    private static IEnumerable<Point2D> Targets(LayoutModel model, PhysicsLayoutOptions options, int leaf, int neighbor)
    {
        var dx = model.CenterX[leaf] - model.CenterX[neighbor];
        var dy = model.CenterY[leaf] - model.CenterY[neighbor];
        var length = Math.Sqrt(dx * dx + dy * dy);
        var current = length < 1e-9 ? Directions[0] : new Point2D(dx / length, dy / length);
        var directions = Directions
            .OrderByDescending(direction => direction.X * current.X + direction.Y * current.Y)
            .Prepend(current);
        var label = LabelSize(model, leaf, neighbor);
        var seen = new HashSet<(long, long)>();
        foreach (var direction in directions)
        {
            // Le libellé du lien tient entre les deux formes, avec sa marge de chaque côté.
            var labelLength = label is { } size
                ? Math.Abs(direction.X) * size.Width + Math.Abs(direction.Y) * size.Height + 2 * LabelMargin
                : 0;
            foreach (var gap in options.LeafGaps)
            {
                var distance = HalfExtent(model, neighbor, direction) + HalfExtent(model, leaf, direction) + Math.Max(gap, labelLength);
                var target = new Point2D(
                    model.CenterX[neighbor] + direction.X * distance,
                    model.CenterY[neighbor] + direction.Y * distance);
                // Une place déjà essayée (libellé plus long que l’écart, direction actuelle sur un axe) ne l’est qu’une fois.
                if (seen.Add(((long)Math.Round(target.X), (long)Math.Round(target.Y))))
                    yield return target;
            }
        }
    }

    /// <summary>Demi-largeur d’une forme dans une direction (projection de son rectangle).</summary>
    private static double HalfExtent(LayoutModel model, int body, Point2D direction) =>
        Math.Abs(direction.X) * model.Width[body] / 2 + Math.Abs(direction.Y) * model.Height[body] / 2;

    /// <summary>Taille du plus grand libellé des liens entre la feuille et sa voisine, ou null.</summary>
    private static Size2D? LabelSize(LayoutModel model, int leaf, int neighbor)
    {
        Size2D? largest = null;
        foreach (var link in model.Links)
        {
            var ends = link.Ends.Select(end => model.Owner[end]).ToHashSet();
            if (!ends.Contains(leaf) || !ends.Contains(neighbor) || link.LabelSize is not { } size)
                continue;
            if (largest is not { } known || size.Width * size.Height > known.Width * known.Height)
                largest = size;
        }
        return largest;
    }
}
