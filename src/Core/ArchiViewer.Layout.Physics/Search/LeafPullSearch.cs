using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Recording;
using ArchiViewer.Layout.Physics.Simulation;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Passe de finition : une forme reliée à une seule autre (une « feuille ») et placée loin d’elle est tirée par son
/// lien, comme une sphère molle, et pousse les formes sur son passage (<see cref="PullSimulation"/>). Les feuilles sont
/// prises de la plus éloignée à la plus proche, sur plusieurs tours (<see cref="PhysicsLayoutOptions.LeafPullRounds"/>)
/// tant qu’un lien raccourcit.
/// <para>Le tirage est noté de loin en loin (<see cref="PhysicsLayoutOptions.LeafPullFrameInterval"/>) ; on garde
/// l’image la plus avancée qui n’ajoute ni chevauchement (formes ou libellés), ni lien sous une forme, ni croisement
/// (compté par la recherche ou visible), ni lien trop près d’une forme, et dont le coût pondéré hors déplacement ne monte
/// pas plus que <see cref="PhysicsLayoutOptions.LeafCostPerPixel"/> par pixel gagné
/// (<see cref="PhysicsLayoutOptions.LeafMaximumCostRise"/> au plus) : le tirage s’arrête là où ça coince. En dernier
/// recours, si aucune image ne convient, la feuille saute sur une place de <see cref="LeafJumpTargets"/>.</para>
/// <para>Le déplacement depuis la disposition de l’utilisateur ne compte pas dans cette passe : la feuille et les formes
/// poussées s’en éloignent pour raccourcir le lien.</para>
/// </summary>
internal static class LeafPullSearch
{
    /// <summary>Applique la passe au modèle ; renvoie la note (avec <paramref name="options"/>) à la fin.</summary>
    public static LayoutScore Apply(
        LayoutModel model, LayoutScore current, Func<PhysicsLayoutOptions, LayoutEvaluator> evaluator,
        PhysicsLayoutOptions options, CancellationToken cancellationToken, TrackRecorder? recorder = null)
    {
        var judged = options with { DisplacementWeight = 0 };
        var start = evaluator(judged);
        var startRoutes = start.BuildRoutes();
        var reference = start.Evaluate(startRoutes);
        var visible = start.CountVisibleCrossings(startRoutes);
        var near = start.FindEdgesNearShapes(startRoutes).Count;
        var evaluations = 0;
        var moved = false;

        // Essaie la disposition du modèle : gardée si elle raccourcit assez le lien sans rien dégrader.
        bool Accepts(int leaf, int neighbor, double gap)
        {
            var gain = gap - Gap(model, leaf, neighbor);
            if (gain < options.LeafMinimumGain)
                return false;
            evaluations++;
            recorder?.Advance(1);
            var trial = evaluator(judged);
            var routes = trial.BuildRoutes();
            var score = trial.Evaluate(routes);
            if (score.Overlaps > reference.Overlaps || score.EdgesThroughShapes > reference.EdgesThroughShapes ||
                score.Crossings > reference.Crossings ||
                score.Weighted > reference.Weighted + Math.Min(gain * options.LeafCostPerPixel, options.LeafMaximumCostRise) + LayoutScore.Tolerance)
                return false;
            var trialVisible = trial.CountVisibleCrossings(routes);
            if (trialVisible > visible)
                return false;
            var trialNear = trial.FindEdgesNearShapes(routes).Count;
            if (trialNear > near)
                return false;
            (reference, visible, near) = (score, trialVisible, trialNear);
            return true;
        }

        for (var round = 0; round < options.LeafPullRounds; round++)
        {
            var improved = false;
            foreach (var (leaf, neighbor) in Leaves(model, options).OrderByDescending(pair => Gap(model, pair.Leaf, pair.Neighbor)).ToList())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (evaluations >= options.MaximumLeafEvaluations)
                    return Final(model, current, evaluator, options, moved);
                var gap = Gap(model, leaf, neighbor);
                if (gap <= options.LinkRestLength)
                    continue;

                var before = model.Snapshot();
                var frames = Pull(model, options, leaf, neighbor, cancellationToken);
                var kept = -1;
                for (var index = frames.Count - 1; index >= 0 && evaluations < options.MaximumLeafEvaluations; index--)
                {
                    model.Restore(frames[index]);
                    if (gap - Gap(model, leaf, neighbor) < options.LeafMinimumGain)
                        break;
                    if (Accepts(leaf, neighbor, gap))
                    {
                        kept = index;
                        break;
                    }
                }

                if (kept >= 0)
                {
                    if (recorder is not null)
                    {
                        // L’animation montre le tirage jusqu’à l’image gardée.
                        for (var index = 0; index < kept; index++)
                        {
                            model.Restore(frames[index]);
                            recorder.Record(model, RecordedStages.LeafPullMotion);
                        }
                        model.Restore(frames[kept]);
                        recorder.Record(model, RecordedStages.LeafPull, evaluator(options).Evaluate());
                    }
                    improved = moved = true;
                    continue;
                }

                model.Restore(before);
                if (Jump(model, options, leaf, neighbor, gap, Accepts, cancellationToken))
                {
                    if (recorder is not null)
                        recorder.Record(model, RecordedStages.LeafJump, evaluator(options).Evaluate());
                    improved = moved = true;
                }
            }
            if (!improved)
                break;
        }
        return Final(model, current, evaluator, options, moved);
    }

    /// <summary>Tire la feuille ; renvoie les images notées (instantanés du modèle), la dernière comprise.</summary>
    private static List<LayoutSnapshot> Pull(
        LayoutModel model, PhysicsLayoutOptions options, int leaf, int neighbor, CancellationToken cancellationToken)
    {
        var simulation = new PullSimulation(model, options, leaf, neighbor);
        var frames = new List<LayoutSnapshot>();
        for (var step = 1; step <= options.LeafPullIterations; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var moved = simulation.Step();
            var settled = simulation.IsDone || moved < 0.05;
            if (step % options.LeafPullFrameInterval == 0 || settled || step == options.LeafPullIterations)
                frames.Add(model.Snapshot());
            if (settled)
                break;
        }
        return frames;
    }

    /// <summary>Dernier recours : la feuille saute sur la première place de repli acceptée.</summary>
    private static bool Jump(
        LayoutModel model, PhysicsLayoutOptions options, int leaf, int neighbor, double gap,
        Func<int, int, double, bool> accepts, CancellationToken cancellationToken)
    {
        foreach (var target in LeafJumpTargets.Of(model, options, leaf, neighbor))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var snapshot = model.Snapshot();
            model.MoveBodyTo(leaf, target.X, target.Y);
            model.SyncSatellites();
            if (gap - Gap(model, leaf, neighbor) >= options.LeafMinimumGain && accepts(leaf, neighbor, gap))
                return true;
            model.Restore(snapshot);
        }
        return false;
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

    /// <summary>Écart de bord à bord entre deux formes (0 si elles se touchent ou se chevauchent).</summary>
    internal static double Gap(LayoutModel model, int first, int second) =>
        Math.Max(0, Geometry2D.Gap(model.GetRect(first), model.GetRect(second)));
}
