using ArchiViewer.Geometry.Edges;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Simulation;

namespace ArchiViewer.Layout.Physics.Search;

/// <summary>
/// Recherche d’un départ : tours de relaxation et de recherches locales jusqu’à ce qu’un tour n’apporte plus rien,
/// puis recuit depuis la meilleure disposition.
/// </summary>
internal static class StartSearch
{
    /// <summary>
    /// Recherche complète depuis la disposition actuelle du modèle, avec le tracé <paramref name="shapes"/> ; le modèle
    /// finit sur la meilleure disposition trouvée. Chaque tour, puis le recuit, compte pour une étape de
    /// <paramref name="tracker"/>.
    /// </summary>
    public static void Run(
        LayoutModel model,
        PhysicsLayoutOptions options,
        IEdgeShapeBuilder shapes,
        SearchProgress tracker,
        CancellationToken cancellationToken)
    {
        var evaluator = new LayoutEvaluator(model, shapes, options);
        var simulation = new ForceSimulation(model, options, evaluator.BuildRoutes);
        var workers = new TrialWorkers(model, shapes, options);
        var swaps = new CrossingSwapSearch(model, workers, evaluator, options);
        var obstacles = new ObstacleSearch(model, simulation, evaluator, options);
        var relocations = new RelocationSearch(model, workers, evaluator, options);
        var blocks = new BlockMoveSearch(model, workers, evaluator, options);

        LayoutScore Local(LayoutScore score)
        {
            score = obstacles.Run(score, cancellationToken);
            score = relocations.Run(score, cancellationToken);
            score = blocks.Run(score, cancellationToken);
            return swaps.Run(score, cancellationToken);
        }

        var bestScore = evaluator.Evaluate();
        var best = model.Snapshot();
        for (var round = 0; round < options.Rounds; round++)
        {
            var temperature = round == 0 ? options.InitialTemperature : options.RefinementTemperature;
            simulation.ForgetRoutes();
            simulation.Run(options.RelaxationIterations, temperature, options.FinalTemperature, cancellationToken);
            OverlapRemover.Apply(model, options, simulation.Routes);
            var score = Local(evaluator.Evaluate());

            if (!score.IsBetterThan(bestScore))
            {
                // Le tour n’a rien apporté : après le premier tour, on s’arrête (les tours restants sont comptés).
                if (round > 0)
                {
                    tracker.Advance(options.Rounds - round, bestScore);
                    break;
                }
                tracker.Advance(1, bestScore);
                continue;
            }
            bestScore = score;
            best = model.Snapshot();
            tracker.Advance(1, bestScore);
        }
        model.Restore(best);
        tracker.Advance(1, Anneal());

        // Recuit depuis la meilleure disposition, s’il reste des fautes ou des croisements à corriger ; renvoie la
        // note de la disposition sur laquelle le modèle finit.
        LayoutScore Anneal()
        {
            if (options.AnnealingSteps <= 0 || bestScore is { Overlaps: 0, EdgesThroughShapes: 0, Crossings: 0 })
                return bestScore;
            var annealed = new AnnealingSearch(model, workers, evaluator, options).Run(bestScore, cancellationToken);
            if (!annealed.IsBetterThan(bestScore))
            {
                model.Restore(best);
                return bestScore;
            }
            annealed = Local(annealed);
            if (annealed.IsBetterThan(bestScore))
                return annealed;
            model.Restore(best);
            return bestScore;
        }
    }
}
