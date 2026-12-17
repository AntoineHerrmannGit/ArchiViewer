using ArchiViewer.Geometry.Shapes;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Recording;
using ArchiViewer.Layout.Physics.Simulation;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Passe de finition : raccourcissement général des liens. Une forme dont un lien dépasse
/// <see cref="PhysicsLayoutOptions.LinkRestLength"/> est tirée par tous ses liens trop longs, comme une sphère molle, et
/// pousse les formes sur son passage (<see cref="PullSimulation"/>). Les formes sont prises des moins reliées aux plus
/// reliées (les plus reliées sont d’ordinaire au centre du diagramme), puis de la plus éloignée de ses voisines à la plus
/// proche, sur plusieurs tours (<see cref="PhysicsLayoutOptions.PullRounds"/>) tant qu’un lien raccourcit.
/// <para>Le gain est mesuré sur tout le diagramme : la somme, sur tous les liens, de leur longueur au-delà de
/// <see cref="PhysicsLayoutOptions.PullTargetGap"/> (<see cref="TotalExcess"/>). Une forme poussée qui éloigne ses
/// propres liens réduit donc le gain, et un lien peut s’allonger si l’ensemble raccourcit.</para>
/// <para>Le tirage est noté de loin en loin (<see cref="PhysicsLayoutOptions.PullFrameInterval"/>) ; on garde
/// l’image la plus avancée qui n’ajoute ni chevauchement (formes ou libellés), ni lien sous une forme, ni croisement
/// (compté par la recherche ou visible), ni lien trop près d’une forme, et dont le coût pondéré hors déplacement ne monte
/// pas plus que <see cref="PhysicsLayoutOptions.PullCostPerPixel"/> par pixel gagné
/// (<see cref="PhysicsLayoutOptions.PullMaximumCostRise"/> au plus) : le tirage s’arrête là où ça coince. En dernier
/// recours, si aucune image ne convient, une forme reliée à une seule autre saute sur une place de
/// <see cref="LeafJumpTargets"/>.</para>
/// <para>Le déplacement depuis la disposition de l’utilisateur ne compte pas dans cette passe : la forme tirée et les
/// formes poussées s’en éloignent pour raccourcir les liens.</para>
/// </summary>
internal static class LinkPullSearch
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

        // Essaie la disposition du modèle : gardée si elle raccourcit assez les liens sans rien dégrader.
        bool Accepts(double excess)
        {
            var gain = excess - TotalExcess(model, options);
            if (gain < options.PullMinimumGain)
                return false;
            evaluations++;
            recorder?.Advance(1);
            var trial = evaluator(judged);
            var routes = trial.BuildRoutes();
            var score = trial.Evaluate(routes);
            if (score.Overlaps > reference.Overlaps || score.EdgesThroughShapes > reference.EdgesThroughShapes ||
                score.Crossings > reference.Crossings ||
                score.Weighted > reference.Weighted + Math.Min(gain * options.PullCostPerPixel, options.PullMaximumCostRise) + LayoutScore.Tolerance)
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

        for (var round = 0; round < options.PullRounds; round++)
        {
            var improved = false;
            foreach (var body in Candidates(model, options))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (evaluations >= options.MaximumPullEvaluations)
                    return Final(model, current, evaluator, options, moved);
                var springs = Springs(model, body);
                if (!springs.Any(neighbor => Gap(model, body, neighbor) > options.LinkRestLength))
                    continue;

                var excess = TotalExcess(model, options);
                var before = model.Snapshot();
                var frames = Pull(model, options, body, springs, cancellationToken);
                var kept = -1;
                for (var index = frames.Count - 1; index >= 0 && evaluations < options.MaximumPullEvaluations; index--)
                {
                    model.Restore(frames[index]);
                    if (Accepts(excess))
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
                            recorder.Record(model, RecordedStages.LinkPullMotion);
                        }
                        model.Restore(frames[kept]);
                        recorder.Record(model, RecordedStages.LinkPull, evaluator(options).Evaluate());
                    }
                    improved = moved = true;
                    continue;
                }

                model.Restore(before);
                if (springs.Count == 1 && Jump(model, options, body, springs[0], excess, Accepts, cancellationToken))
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

    /// <summary>Tire la forme ; renvoie les images notées (instantanés du modèle), la dernière comprise.</summary>
    private static List<LayoutSnapshot> Pull(
        LayoutModel model, PhysicsLayoutOptions options, int body, IReadOnlyList<int> springs,
        CancellationToken cancellationToken)
    {
        var simulation = new PullSimulation(model, options, body, springs);
        var frames = new List<LayoutSnapshot>();
        for (var step = 1; step <= options.PullIterations; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var moved = simulation.Step();
            var settled = simulation.IsDone || moved < 0.05;
            if (step % options.PullFrameInterval == 0 || settled || step == options.PullIterations)
                frames.Add(model.Snapshot());
            if (settled)
                break;
        }
        return frames;
    }

    /// <summary>Dernier recours pour une forme reliée à une seule autre : saut sur la première place de repli acceptée.</summary>
    private static bool Jump(
        LayoutModel model, PhysicsLayoutOptions options, int leaf, int neighbor, double excess,
        Func<double, bool> accepts, CancellationToken cancellationToken)
    {
        foreach (var target in LeafJumpTargets.Of(model, options, leaf, neighbor))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var snapshot = model.Snapshot();
            model.MoveBodyTo(leaf, target.X, target.Y);
            model.SyncSatellites();
            if (accepts(excess))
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
    /// Formes à tirer, dans l’ordre : corps mobiles dont un lien qui tire dépasse
    /// <see cref="PhysicsLayoutOptions.LinkRestLength"/>, des moins reliés aux plus reliés, puis du plus éloigné de ses
    /// voisines au plus proche (puis dans l’ordre des formes).
    /// </summary>
    internal static IReadOnlyList<int> Candidates(LayoutModel model, PhysicsLayoutOptions options) =>
        model.Movers
            .Select(body => (Body: body, Degree: model.MoverNeighbors(body).Count,
                Farthest: Springs(model, body).Select(neighbor => Gap(model, body, neighbor)).DefaultIfEmpty(0).Max()))
            .Where(candidate => candidate.Farthest > options.LinkRestLength)
            .OrderBy(candidate => candidate.Degree)
            .ThenByDescending(candidate => candidate.Farthest)
            .ThenBy(candidate => candidate.Body)
            .Select(candidate => candidate.Body)
            .ToList();

    /// <summary>
    /// Voisines qui tirent une forme : ses voisines mobiles ; pour une forme d’un groupe, seulement celles du même groupe
    /// (sinon elle quitterait son groupe).
    /// </summary>
    internal static IReadOnlyList<int> Springs(LayoutModel model, int body) =>
        model.MoverNeighbors(body)
            .Where(neighbor => model.GroupIndex[body] < 0 || model.GroupIndex[body] == model.GroupIndex[neighbor])
            .ToList();

    /// <summary>
    /// Excès total des liens : somme, sur les liens entre deux corps différents, de leur écart de bord à bord au-delà de
    /// <see cref="PhysicsLayoutOptions.PullTargetGap"/>.
    /// </summary>
    internal static double TotalExcess(LayoutModel model, PhysicsLayoutOptions options)
    {
        var total = 0.0;
        foreach (var link in model.Links)
        {
            if (model.Owner[link.Source] == model.Owner[link.Target])
                continue;
            total += Math.Max(0, Gap(model, link.Source, link.Target) - options.PullTargetGap);
        }
        return total;
    }

    /// <summary>Écart de bord à bord entre deux formes (0 si elles se touchent ou se chevauchent).</summary>
    internal static double Gap(LayoutModel model, int first, int second) =>
        Math.Max(0, Geometry2D.Gap(model.GetRect(first), model.GetRect(second)));
}
