using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Recording;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Recuit simulé déterministe. Les autres recherches n’acceptent que des mouvements qui améliorent la note :
/// elles s’arrêtent dans une disposition « bonne mais pas la meilleure ». Le recuit accepte aussi, parfois,
/// un mouvement qui dégrade un peu la note (d’autant moins souvent que la température baisse), ce qui permet
/// de franchir ces étapes moins bonnes vers une meilleure disposition.
/// <list type="bullet">
/// <item>Mouvements proposés : une forme déplacée près de l’un de ses voisins, deux formes échangées,
/// un bloc retourné ou tourné. Les formes en faute sont choisies plus souvent.</item>
/// <item>Pour décider, il faut une seule valeur : chaque faute prioritaire coûte
/// <see cref="PhysicsLayoutOptions.AnnealingFaultCost"/>. La meilleure disposition rencontrée, elle,
/// est choisie avec la note habituelle (lexicographique), et c’est elle qui est rendue.</item>
/// <item>Le hasard vient d’une suite pseudo-aléatoire à graine fixe : le calcul reste reproductible.</item>
/// </list>
/// </summary>
internal sealed class AnnealingSearch(
    LayoutModel model,
    TrialWorkers workers,
    LayoutEvaluator evaluator,
    PhysicsLayoutOptions options)
{
    /// <summary>Probabilité de choisir une forme en faute plutôt qu’une forme quelconque.</summary>
    public const double FaultyPreference = 0.75;

    private readonly RelocationCandidates _candidates = new(model, options);
    private readonly IReadOnlyList<int[]> _blocks = BlockMoveSearch.FindBlocks(model);
    private readonly DeterministicRandom _random = new(options.AnnealingSeed);

    /// <summary>Lance le recuit ; le modèle finit sur la meilleure disposition rencontrée, dont la note est renvoyée.</summary>
    public LayoutScore Run(LayoutScore current, CancellationToken cancellationToken, TrackRecorder? recorder = null)
    {
        var steps = options.AnnealingSteps;
        var best = current;
        var bestSnapshot = model.Snapshot();
        var energy = Energy(current);
        var penalties = Trial.Penalties(model, evaluator);
        var linked = model.Movers.Where(body => model.MoverNeighbors(body).Count > 0).ToArray();
        if (linked.Length < 2)
            return current;

        // Évaluation par lots, sans changer le résultat : tant que les pas sont refusés, la disposition, les pénalités
        // et donc les propositions suivantes ne dépendent que des tirages. Un lot prépare ainsi plusieurs pas comme
        // s’ils devaient tous être refusés, les évalue en parallèle, puis les parcourt dans l’ordre : au premier pas
        // accepté, la suite du lot est oubliée et le générateur revient à l’état qui suivait ce pas.
        var step = 0;
        while (step < steps)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var count = Math.Min(TrialWorkers.BatchSize, steps - step);
            var moves = new Action<LayoutModel>[count];
            var draws = new double[count];
            var states = new ulong[count];
            for (var index = 0; index < count; index++)
            {
                moves[index] = Propose(linked, penalties);
                // Tirage fait à chaque pas, accepté ou non : la suite ne dépend pas des décisions précédentes.
                draws[index] = _random.NextDouble();
                states[index] = _random.State;
            }

            var results = workers.Try(model.Snapshot(), moves, cancellationToken);
            var taken = count;
            var accepted = false;
            for (var index = 0; index < count; index++)
            {
                var progress = steps <= 1 ? 1 : (double)(step + index) / (steps - 1);
                var temperature = options.AnnealingStartTemperature *
                                  Math.Pow(options.AnnealingEndTemperature / options.AnnealingStartTemperature, progress);
                var (score, snapshot) = results[index];
                var delta = Energy(score) - energy;
                if (delta > 0 && draws[index] >= Math.Exp(-delta / temperature))
                    continue;

                model.Restore(snapshot);
                energy += delta;
                penalties = Trial.Penalties(model, evaluator);
                if (score.IsBetterThan(best))
                {
                    best = score;
                    bestSnapshot = snapshot;
                }
                _random.State = states[index];
                taken = index + 1;
                accepted = true;
                recorder?.Advance(taken);
                recorder?.Record(model, RecordedStages.Annealing, score);
                break;
            }
            if (!accepted)
                recorder?.Advance(count);
            step += taken;
        }

        model.Restore(bestSnapshot);
        return best;
    }

    private double Energy(LayoutScore score) =>
        (score.Superposed + score.Overlaps + score.EdgesThroughShapes) * options.AnnealingFaultCost + score.Weighted;

    /// <summary>Applique un mouvement tiré au hasard (relocalisation, échange ou bloc).</summary>
    /// <summary>Tire un déplacement depuis la disposition courante, sans l’appliquer.</summary>
    private Action<LayoutModel> Propose(int[] linked, int[] penalties)
    {
        var kind = _random.Next(_blocks.Count > 0 ? 3 : 2);
        var body = ChooseBody(linked, penalties);
        switch (kind)
        {
            case 0:
                var places = _candidates.Around(body);
                var place = _random.Pick(places);
                return trial => trial.MoveBodyTo(body, place.X, place.Y);
            case 1:
                var others = model.Movers.Where(other => other != body).ToArray();
                var partner = _random.Pick(others);
                return trial => trial.SwapBodies(body, partner);
            default:
                var containing = _blocks.Where(block => block.Contains(body)).ToArray();
                var block = containing.Length > 0 ? _random.Pick(containing) : _random.Pick(_blocks);
                var transform = _random.Pick(BlockMoveSearch.Transforms);
                return trial => BlockMoveSearch.Apply(trial, block, transform);
        }
    }

    private int ChooseBody(int[] linked, int[] penalties)
    {
        var total = linked.Sum(body => penalties[body]);
        if (total == 0 || _random.NextDouble() >= FaultyPreference)
            return _random.Pick(linked);

        var draw = _random.Next(total);
        foreach (var body in linked)
        {
            draw -= penalties[body];
            if (draw < 0)
                return body;
        }
        return linked[^1];
    }
}
