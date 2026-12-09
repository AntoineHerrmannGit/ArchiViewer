using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Simulation;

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
    ForceSimulation simulation,
    LayoutEvaluator evaluator,
    PhysicsLayoutOptions options)
{
    /// <summary>Probabilité de choisir une forme en faute plutôt qu’une forme quelconque.</summary>
    public const double FaultyPreference = 0.75;

    private readonly RelocationCandidates _candidates = new(model, options);
    private readonly IReadOnlyList<int[]> _blocks = new BlockMoveSearch(model, simulation, evaluator, options).Blocks;
    private readonly DeterministicRandom _random = new(options.AnnealingSeed);

    /// <summary>Lance le recuit ; le modèle finit sur la meilleure disposition rencontrée, dont la note est renvoyée.</summary>
    public LayoutScore Run(LayoutScore current, CancellationToken cancellationToken)
    {
        var steps = options.AnnealingSteps;
        var best = current;
        var bestSnapshot = model.Snapshot();
        var energy = Energy(current);
        var penalties = Trial.Penalties(model, evaluator);
        var linked = model.Movers.Where(body => model.MoverNeighbors(body).Count > 0).ToArray();
        if (linked.Length < 2)
            return current;

        for (var step = 0; step < steps; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var temperature = options.AnnealingStartTemperature *
                              Math.Pow(options.AnnealingEndTemperature / options.AnnealingStartTemperature, steps <= 1 ? 1 : (double)step / (steps - 1));

            var snapshot = model.Snapshot();
            Propose(linked, penalties);
            Trial.Settle(model, simulation, options, cancellationToken);
            var score = evaluator.Evaluate();
            var delta = Energy(score) - energy;

            // Tirage fait à chaque pas, accepté ou non : la suite ne dépend pas des décisions précédentes.
            var draw = _random.NextDouble();
            if (delta <= 0 || draw < Math.Exp(-delta / temperature))
            {
                energy += delta;
                penalties = Trial.Penalties(model, evaluator);
                if (score.IsBetterThan(best))
                {
                    best = score;
                    bestSnapshot = model.Snapshot();
                }
            }
            else
            {
                model.Restore(snapshot);
            }
        }

        model.Restore(bestSnapshot);
        return best;
    }

    private double Energy(LayoutScore score) =>
        (score.Overlaps + score.EdgesThroughShapes) * options.AnnealingFaultCost + score.Weighted;

    /// <summary>Applique un mouvement tiré au hasard (relocalisation, échange ou bloc).</summary>
    private void Propose(int[] linked, int[] penalties)
    {
        var kind = _random.Next(_blocks.Count > 0 ? 3 : 2);
        var body = ChooseBody(linked, penalties);
        switch (kind)
        {
            case 0:
                var places = _candidates.Around(body);
                var place = _random.Pick(places);
                model.MoveBodyTo(body, place.X, place.Y);
                break;
            case 1:
                var others = model.Movers.Where(other => other != body).ToArray();
                model.SwapBodies(body, _random.Pick(others));
                break;
            default:
                var containing = _blocks.Where(block => block.Contains(body)).ToArray();
                var block = containing.Length > 0 ? _random.Pick(containing) : _random.Pick(_blocks);
                BlockMoveSearch.Apply(model, block, _random.Pick(BlockMoveSearch.Transforms));
                break;
        }
        model.SyncSatellites();
    }

    /// <summary>Une forme reliée, de préférence en faute (tirée en proportion de sa pénalité).</summary>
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
