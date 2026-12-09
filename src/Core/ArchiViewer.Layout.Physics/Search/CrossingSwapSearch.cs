using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Simulation;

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
    ForceSimulation simulation,
    LayoutEvaluator evaluator,
    PhysicsLayoutOptions options)
{
    private int _evaluations;

    /// <summary>Échanges évalués depuis la création (le budget est partagé par tous les tours).</summary>
    public int Evaluations => _evaluations;

    /// <summary>Applique les échanges bénéfiques et renvoie la note de la disposition obtenue.</summary>
    public LayoutScore Run(LayoutScore current, CancellationToken cancellationToken)
    {
        var tried = new HashSet<(int, int, int)>();
        var improved = true;
        while (improved && _evaluations < options.MaximumSwapEvaluations)
        {
            improved = false;
            evaluator.Evaluate(out var crossings);
            foreach (var (first, second) in crossings)
            {
                foreach (var (a, b) in Candidates(model.Links[first], model.Links[second]))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (_evaluations >= options.MaximumSwapEvaluations)
                        return current;

                    // Ne pas réessayer le même échange depuis la même disposition.
                    var key = (a, b, model.Fingerprint());
                    if (!tried.Add(key))
                        continue;

                    var snapshot = model.Snapshot();
                    model.SwapBodies(a, b);
                    Trial.Settle(model, simulation, options, cancellationToken);
                    _evaluations++;
                    var score = evaluator.Evaluate();
                    if (score.IsBetterThan(current))
                    {
                        current = score;
                        improved = true;
                        break;
                    }
                    model.Restore(snapshot);
                }
                if (improved)
                    break;
            }
        }
        return current;
    }

    /// <summary>Paires de corps mobiles (porteurs) à échanger, sans doublon, dans un ordre fixe.</summary>
    private IEnumerable<(int, int)> Candidates(LayoutLink first, LayoutLink second)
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
