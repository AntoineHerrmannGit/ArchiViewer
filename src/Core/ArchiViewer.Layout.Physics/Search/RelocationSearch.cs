using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Recording;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Relocalisations : une forme en faute (croisements, lien sous une forme) est essayée loin de sa place.
/// <list type="bullet">
/// <item>aux places les plus prometteuses autour de ses voisins (<see cref="RelocationCandidates"/>) ;</item>
/// <item>à la place des formes les plus proches du point d’équilibre de ses voisins (échange à longue distance).</item>
/// </list>
/// Chaque essai est suivi d’une courte relaxation puis jugé avec le vrai tracé des liens. Le meilleur essai
/// est gardé s’il améliore la note ; sinon on revient exactement à l’état d’avant. Les forces seules ne font pas
/// ces mouvements : la forme devrait traverser des formes et des liens, ce qui est d’abord pire.
/// </summary>
internal sealed class RelocationSearch(
    LayoutModel model,
    TrialWorkers workers,
    LayoutEvaluator evaluator,
    PhysicsLayoutOptions options)
{
    /// <summary>Nombre de formes, proches du point d’équilibre des voisins, avec lesquelles un échange est essayé.</summary>
    public const int SwapPartners = 2;

    private readonly RelocationCandidates _candidates = new(model, options);
    private readonly HashSet<(int Body, int State)> _tried = [];
    private int _evaluations;

    public LayoutScore Run(LayoutScore current, CancellationToken cancellationToken, TrackRecorder? recorder = null)
    {
        // Les formes pénalisées sont essayées dans l’ordre ; la première dont un essai améliore la note prend le
        // meilleur de ses essais, puis on recommence depuis la nouvelle disposition. Une forme qui échoue ne change
        // rien : les essais de plusieurs formes successives sont donc évalués ensemble, en parallèle, et parcourus
        // dans l’ordre comme s’ils l’avaient été l’un après l’autre.
        while (_evaluations < options.MaximumRelocationEvaluations)
        {
            var penalties = Trial.Penalties(model, evaluator);
            var fingerprint = model.Fingerprint();
            var bodies = new Queue<int>(Trial.PenalizedMovers(model, penalties).Where(body => !_tried.Contains((body, fingerprint))));
            if (!TryBodies(bodies, fingerprint, ref current, cancellationToken, recorder))
                return current;
            recorder?.Record(model, RecordedStages.Relocations, current);
        }
        return current;
    }

    /// <summary>Essaie les formes de la file par lots ; vrai si l’une d’elles a été déplacée.</summary>
    private bool TryBodies(
        Queue<int> bodies, int fingerprint, ref LayoutScore current, CancellationToken cancellationToken, TrackRecorder? recorder)
    {
        var start = model.Snapshot();
        while (bodies.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var batch = new List<(int Body, int First, int Count)>();
            var moves = new List<Action<LayoutModel>>();
            var budget = options.MaximumRelocationEvaluations - _evaluations;
            while (bodies.Count > 0 && moves.Count < TrialWorkers.BatchSize && budget - moves.Count > 0)
            {
                var body = bodies.Dequeue();
                var own = Moves(body);
                var count = Math.Min(own.Count, budget - moves.Count);
                batch.Add((body, moves.Count, count));
                moves.AddRange(own.Take(count));
            }
            if (batch.Count == 0)
                return false;

            var results = workers.Try(start, moves, cancellationToken);
            foreach (var (body, first, count) in batch)
            {
                _tried.Add((body, fingerprint));
                _evaluations += count;
                recorder?.Advance(count);
                var bestScore = current;
                LayoutSnapshot? best = null;
                for (var index = first; index < first + count; index++)
                {
                    if (results[index].Score.IsBetterThan(bestScore))
                        (bestScore, best) = results[index];
                }
                if (best is null)
                    continue;
                model.Restore(best);
                current = bestScore;
                return true;
            }
            if (_evaluations >= options.MaximumRelocationEvaluations)
                return false;
        }
        return false;
    }

    /// <summary>
    /// Essais d’une forme : chaque place candidate, puis des échanges à longue distance avec les formes les plus
    /// proches du point d’équilibre de ses voisins. Aucun pour une forme sans voisin.
    /// </summary>
    private List<Action<LayoutModel>> Moves(int body)
    {
        var moves = new List<Action<LayoutModel>>();
        var neighbors = model.MoverNeighbors(body);
        if (neighbors.Count == 0)
            return moves;
        foreach (var place in _candidates.Best(body, options.RelocationCandidates))
            moves.Add(trial => trial.MoveBodyTo(body, place.X, place.Y));
        var target = _candidates.Barycenter(neighbors);
        var partners = model.Movers
            .Where(other => other != body && !neighbors.Contains(other))
            .OrderBy(other => Square(model.CenterX[other] - target.X) + Square(model.CenterY[other] - target.Y))
            .ThenBy(other => other)
            .Take(SwapPartners);
        foreach (var partner in partners)
            moves.Add(trial => trial.SwapBodies(body, partner));
        return moves;
    }

    private static double Square(double value) => value * value;
}
