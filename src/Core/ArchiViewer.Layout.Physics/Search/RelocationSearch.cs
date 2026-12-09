using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Simulation;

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
    ForceSimulation simulation,
    LayoutEvaluator evaluator,
    PhysicsLayoutOptions options)
{
    /// <summary>Nombre de formes, proches du point d’équilibre des voisins, avec lesquelles un échange est essayé.</summary>
    public const int SwapPartners = 2;

    private readonly RelocationCandidates _candidates = new(model, options);
    private readonly HashSet<(int Body, int State)> _tried = [];
    private int _evaluations;

    public LayoutScore Run(LayoutScore current, CancellationToken cancellationToken)
    {
        var improved = true;
        while (improved && _evaluations < options.MaximumRelocationEvaluations)
        {
            improved = false;
            var penalties = Trial.Penalties(model, evaluator);
            foreach (var body in Trial.PenalizedMovers(model, penalties))
            {
                if (_evaluations >= options.MaximumRelocationEvaluations)
                    return current;
                if (!_tried.Add((body, model.Fingerprint())))
                    continue;

                if (TryRelocate(body, ref current, cancellationToken))
                {
                    improved = true;
                    break;
                }
            }
        }
        return current;
    }

    /// <summary>Essaie les places candidates du corps ; applique la meilleure si elle améliore la note.</summary>
    private bool TryRelocate(int body, ref LayoutScore current, CancellationToken cancellationToken)
    {
        var neighbors = model.MoverNeighbors(body);
        if (neighbors.Count == 0)
            return false;

        var before = model.Snapshot();
        var bestScore = current;
        LayoutSnapshot? best = null;

        void Judge()
        {
            Trial.Settle(model, simulation, options, cancellationToken);
            _evaluations++;
            var score = evaluator.Evaluate();
            if (score.IsBetterThan(bestScore))
            {
                bestScore = score;
                best = model.Snapshot();
            }
            model.Restore(before);
        }

        foreach (var place in _candidates.Best(body, options.RelocationCandidates))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_evaluations >= options.MaximumRelocationEvaluations)
                break;
            model.MoveBodyTo(body, place.X, place.Y);
            Judge();
        }

        // Échanges à longue distance : avec les formes les plus proches du point d’équilibre des voisins.
        var target = _candidates.Barycenter(neighbors);
        var partners = model.Movers
            .Where(other => other != body && !neighbors.Contains(other))
            .OrderBy(other => Square(model.CenterX[other] - target.X) + Square(model.CenterY[other] - target.Y))
            .ThenBy(other => other)
            .Take(SwapPartners);
        foreach (var partner in partners)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_evaluations >= options.MaximumRelocationEvaluations)
                break;
            model.SwapBodies(body, partner);
            Judge();
        }

        if (best is null)
            return false;
        model.Restore(best);
        current = bestScore;
        return true;
    }

    private static double Square(double value) => value * value;
}
