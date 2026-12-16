using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Recording;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Échanges de formes sur les croisements. Si les liens a–b et c–d se croisent, on essaie d’échanger
/// une extrémité de l’un avec une extrémité de l’autre (a↔c, a↔d, b↔c, b↔d). Après l’échange, le système
/// évolue un peu (courte relaxation, les formes n’ayant pas la même taille), puis on évalue :
/// si la disposition est meilleure on la garde, sinon on revient exactement à l’état d’avant.
/// <para>
/// On échange les centres des formes, et aussi leurs ancrages : sans cela, le ressort d’ancrage ramènerait
/// chaque forme à sa place et annulerait l’échange. Une forme Texte collée à une autre est échangée avec sa porteuse.
/// </para>
/// </summary>
internal sealed class CrossingSwapSearch(
    LayoutModel model,
    TrialWorkers workers,
    LayoutEvaluator evaluator,
    PhysicsLayoutOptions options)
{
    private int _evaluations;

    /// <summary>Échanges évalués depuis la création (le budget est partagé par tous les tours).</summary>
    public int Evaluations => _evaluations;

    /// <summary>Applique les échanges bénéfiques et renvoie la note de la disposition obtenue.</summary>
    public LayoutScore Run(LayoutScore current, CancellationToken cancellationToken, TrackRecorder? recorder = null)
    {
        var tried = new HashSet<(int, int, int)>();
        while (_evaluations < options.MaximumSwapEvaluations)
        {
            // Échanges à essayer depuis cette disposition, dans l’ordre des croisements, sans ceux déjà essayés depuis
            // elle, dans la limite du budget ; le premier qui améliore est gardé.
            evaluator.Evaluate(out var crossings);
            var fingerprint = model.Fingerprint();
            var pairs = new List<(int A, int B)>();
            foreach (var (first, second) in crossings)
            {
                foreach (var pair in Candidates(model.Links[first], model.Links[second]))
                {
                    if (!tried.Contains((pair.A, pair.B, fingerprint)) && !pairs.Contains(pair))
                        pairs.Add(pair);
                }
            }
            if (pairs.Count > options.MaximumSwapEvaluations - _evaluations)
                pairs.RemoveRange(options.MaximumSwapEvaluations - _evaluations, pairs.Count - (options.MaximumSwapEvaluations - _evaluations));
            if (pairs.Count == 0)
                return current;
            cancellationToken.ThrowIfCancellationRequested();

            var moves = pairs.Select(pair => (Action<LayoutModel>)(trial => trial.SwapBodies(pair.A, pair.B))).ToArray();
            var found = workers.FirstBetter(model.Snapshot(), moves, current, cancellationToken);
            var tries = found is { } better ? better.Index + 1 : pairs.Count;
            for (var index = 0; index < tries; index++)
                tried.Add((pairs[index].A, pairs[index].B, fingerprint));
            _evaluations += tries;
            recorder?.Advance(tries);
            if (found is not { } kept)
                return current;
            model.Restore(kept.Snapshot);
            current = kept.Score;
            recorder?.Record(model, RecordedStages.Swaps, current);
        }
        return current;
    }

    private IEnumerable<(int A, int B)> Candidates(LayoutLink first, LayoutLink second)
    {
        var seen = new HashSet<(int, int)>();
        foreach (var x in first.Ends.Select(end => model.Owner[end]))
        {
            foreach (var y in second.Ends.Select(end => model.Owner[end]))
            {
                if (x == y)
                    continue;
                var pair = x < y ? (x, y) : (y, x);
                if (seen.Add(pair))
                    yield return pair;
            }
        }
    }

}
