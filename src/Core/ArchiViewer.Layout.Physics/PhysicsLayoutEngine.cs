using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Search;
using ArchiViewer.Layout.Physics.Simulation;
using ArchiViewer.Layout.Physics.Starts;

namespace ArchiViewer.Layout.Physics;

/// <summary>
/// Moteur de mise en page « physique ». Les formes sont des corps soumis à des forces (liens attractifs,
/// répulsion de contact, cohésion des groupes, ancrage à la position de départ…) ; une recherche par échanges
/// réduit ensuite les croisements de liens. Toute disposition candidate est notée avec un tracé exact des liens :
/// le tracé de recherche pendant la recherche, puis le tracé dessiné pour l’affinage et le bilan.
/// <para>Déroulement :</para>
/// <list type="number">
/// <item>Modèle : satellites (textes collés), groupes, familles de la matrice d’adjacence.</item>
/// <item>Pour chaque tour : relaxation (la température baisse), suppression des chevauchements,
/// déplacements ciblés des formes traversées par un lien, relocalisations lointaines des formes en faute,
/// retournements et échanges de blocs, puis échanges sur les croisements.
/// On s’arrête quand un tour n’apporte plus rien.</item>
/// <item>Un recuit simulé déterministe part ensuite de la meilleure disposition, pour sortir d’un optimum local ;
/// s’il trouve mieux, les recherches locales affinent son résultat.</item>
/// <item>Ce déroulement est lancé depuis plusieurs départs en parallèle : la disposition de l’utilisateur avec
/// plusieurs réglages, et des dispositions calculées à partir des seuls liens (par couches, en grille par familles).
/// On garde la meilleure disposition.</item>
/// <item>Affinage : quatre départs locaux reprennent cette disposition avec le tracé dessiné (extrémités sur le contour,
/// liens écartés). La meilleure, notée avec ce tracé, n’est renvoyée que si elle est nettement meilleure que celle de
/// départ.</item>
/// <item>Si des formes sont passées en coordonnées négatives, tout le diagramme est décalé d’un bloc.</item>
/// </list>
/// Le budget est un nombre d’itérations, pas une durée : le même diagramme donne le même résultat sur toutes les machines.
/// </summary>
/// <param name="edgeShapes">Tracé des liens, le même qu’à l’écran.</param>
/// <param name="options">Réglages ; par défaut, ceux de <see cref="PhysicsLayoutOptions"/>.</param>
/// <param name="labels">Encombrement des libellés des liens ; par défaut, une estimation.</param>
public sealed class PhysicsLayoutEngine(
    IEdgeShapeBuilder edgeShapes,
    PhysicsLayoutOptions? options = null,
    IEdgeLabelMeasurer? labels = null) : ILayoutEngine
{
    public const string EngineId = "physique";

    private readonly PhysicsLayoutOptions _options = options ?? new PhysicsLayoutOptions();

    public string Id => EngineId;

    public string DisplayName => "Disposition physique";

    public LayoutResult Compute(
        DiagramDocument document,
        CancellationToken cancellationToken = default,
        IProgress<LayoutProgress>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        var reference = LayoutModel.Build(document, labels);
        if (reference.Count < 2)
            return new LayoutResult(new Dictionary<Guid, Point2D>(), new LayoutReport(false, 0, 0, 0, 0));

        var initialEvaluator = new LayoutEvaluator(reference, edgeShapes, _options);
        var initialScore = initialEvaluator.Evaluate();
        var initialNear = initialEvaluator.FindEdgesNearShapes().Count;
        var initialVisible = initialEvaluator.CountVisibleCrossings();
        var initialFaults = SearchProgress.Faults(initialScore);

        // 1. Recherche : plusieurs départs indépendants, calculés en parallèle avec le tracé de recherche, proche de la
        //    droite entre les centres (les heuristiques raisonnent sur cette droite) ; chacun est noté avec les réglages
        //    de référence. Avancement : les tours de chaque départ, puis son recuit.
        // 2. Affinage : depuis la meilleure disposition, quelques départs locaux avec le tracé dessiné (extrémités sur le
        //    contour, liens écartés), pour que le résultat soit jugé sur ce que l’utilisateur verra.
        var searchShapes = edgeShapes.SearchShapes;
        var plans = StartPlans(_options);
        var refinements = RefinementPlans(_options);
        var tracker = new SearchProgress(
            progress, plans.Count + refinements.Count, plans.Max(plan => plan.Options.Rounds) + 1, initialFaults);
        var outcomes = new (LayoutSnapshot Snapshot, LayoutScore Score)[plans.Count];
        Parallel.For(0, plans.Count, new ParallelOptions { CancellationToken = cancellationToken }, index =>
        {
            var model = LayoutModel.Build(document, labels);
            GlobalStarts.Apply(model, plans[index].Options, plans[index].Kind);
            Search(model, plans[index].Options, searchShapes, tracker, cancellationToken);
            outcomes[index] = (model.Snapshot(), new LayoutEvaluator(model, searchShapes, _options).Evaluate());
        });
        var found = outcomes[Best(outcomes)].Snapshot;

        // Candidats de l’affinage, notés avec le tracé dessiné : la disposition trouvée telle quelle, puis chaque départ
        // local repris depuis elle.
        var candidates = new (LayoutSnapshot Snapshot, LayoutScore Score)[refinements.Count + 1];
        reference.Restore(found);
        candidates[0] = (found, new LayoutEvaluator(reference, edgeShapes, _options).Evaluate());
        Parallel.For(0, refinements.Count, new ParallelOptions { CancellationToken = cancellationToken }, index =>
        {
            var model = LayoutModel.Build(document, labels);
            model.Restore(found);
            Search(model, refinements[index].Options, edgeShapes, tracker, cancellationToken);
            candidates[index + 1] = (model.Snapshot(), new LayoutEvaluator(model, edgeShapes, _options).Evaluate());
        });

        // Points d’attache fixés : gardés, sauf ceux qui nuisent dans la disposition retenue.
        var best = Best(candidates);
        reference.Restore(candidates[best].Snapshot);
        var bestScore = AnchorPruning.Apply(reference, candidates[best].Score,
            () => new LayoutEvaluator(reference, edgeShapes, _options).Evaluate());
        if (!IsWorthApplying(bestScore, initialScore))
        {
            // Pas de meilleure disposition : la disposition de départ est seulement dégagée des liens qui frôlent une forme.
            var initial = LayoutModel.Build(document, labels);
            var (clearedInitial, nearInitial, visibleInitial) = ClearanceSearch.Apply(initial, initialScore,
                () => new LayoutEvaluator(initial, edgeShapes, _options), _options, cancellationToken);
            progress?.Report(new LayoutProgress(1, initialFaults, SearchProgress.Faults(clearedInitial)));
            if (nearInitial < initialNear)
            {
                return new LayoutResult(
                    ToPositions(initial),
                    new LayoutReport(true, initialVisible, visibleInitial, clearedInitial.Overlaps,
                        clearedInitial.EdgesThroughShapes, initialScore.Overlaps, initialScore.EdgesThroughShapes, initialNear, nearInitial),
                    EdgeAnchors: AnchorPruning.Kept(initial));
            }
            return new LayoutResult(
                new Dictionary<Guid, Point2D>(),
                new LayoutReport(false, initialVisible, initialVisible, initialScore.Overlaps, initialScore.EdgesThroughShapes,
                    initialScore.Overlaps, initialScore.EdgesThroughShapes, initialNear, initialNear));
        }

        // 3. Dégagement : les formes frôlées par un lien en sont écartées, sans ajouter d’autre défaut.
        var (clearedScore, near, visible) = ClearanceSearch.Apply(reference, bestScore,
            () => new LayoutEvaluator(reference, edgeShapes, _options), _options, cancellationToken);

        progress?.Report(new LayoutProgress(1, initialFaults, SearchProgress.Faults(clearedScore)));
        return new LayoutResult(
            ToPositions(reference),
            new LayoutReport(true, initialVisible, visible, clearedScore.Overlaps, clearedScore.EdgesThroughShapes,
                initialScore.Overlaps, initialScore.EdgesThroughShapes, initialNear, near),
            EdgeAnchors: AnchorPruning.Kept(reference));
    }

    /// <summary>
    /// Réglages des départs. Le système de forces est chaotique : de petites différences mènent à des équilibres
    /// différents, plus ou moins bons. Plutôt que de dépendre d’une seule trajectoire, on essaie quelques variantes
    /// déterministes (liens plus longs et marges plus grandes laissent plus de place pour démêler ; un départ sans
    /// les familles de la matrice), et on garde la meilleure.
    /// </summary>
    internal static IReadOnlyList<PhysicsLayoutOptions> StartVariants(PhysicsLayoutOptions options) =>
    [
        options,
        options with { LinkRestLength = options.LinkRestLength * 1.25, Margin = options.Margin * 1.2 },
        options with { LinkRestLength = options.LinkRestLength * 1.5, Margin = options.Margin * 1.4 },
        options with { BlockStiffness = 0, BlockSpreadWeight = 0 }
    ];

    /// <summary>
    /// Tous les départs : la disposition de l’utilisateur avec chaque réglage de <see cref="StartVariants"/>, puis,
    /// si <see cref="PhysicsLayoutOptions.UseGlobalStarts"/>, les départs globaux. Chaque départ a sa propre graine
    /// de recuit. L’ordre compte : à note égale, le premier départ l’emporte (la disposition de l’utilisateur).
    /// </summary>
    internal static IReadOnlyList<StartPlan> StartPlans(PhysicsLayoutOptions options)
    {
        var plans = StartVariants(options).Select(variant => new StartPlan(variant, StartKind.Current)).ToList();
        if (options.UseGlobalStarts)
        {
            plans.Add(new StartPlan(options, StartKind.LayeredVertical));
            plans.Add(new StartPlan(options, StartKind.LayeredHorizontal));
            plans.Add(new StartPlan(options, StartKind.FamilyGrid));
        }
        return plans
            .Select((plan, index) => plan with { Options = plan.Options with { AnnealingSeed = options.AnnealingSeed + (ulong)index } })
            .ToArray();
    }

    /// <summary>
    /// Départs de l’affinage : la disposition trouvée, reprise avec chaque réglage de <see cref="StartVariants"/>, et
    /// des graines de recuit distinctes de celles de la recherche.
    /// </summary>
    internal static IReadOnlyList<StartPlan> RefinementPlans(PhysicsLayoutOptions options) =>
        StartVariants(options)
            .Select((variant, index) => new StartPlan(
                variant with { AnnealingSeed = options.AnnealingSeed + 100 + (ulong)index }, StartKind.Current))
            .ToArray();

    /// <summary>Meilleure disposition ; à égalité, la première (le choix ne dépend pas de l’ordre d’exécution).</summary>
    private static int Best((LayoutSnapshot Snapshot, LayoutScore Score)[] outcomes)
    {
        var best = 0;
        for (var index = 1; index < outcomes.Length; index++)
        {
            if (outcomes[index].Score.IsBetterThan(outcomes[best].Score))
                best = index;
        }
        return best;
    }

    /// <summary>
    /// Recherche complète depuis la disposition actuelle du modèle, avec le tracé <paramref name="shapes"/> ; le modèle
    /// finit sur la meilleure disposition trouvée. Chaque tour, puis le recuit, compte pour une étape de
    /// <paramref name="tracker"/>.
    /// </summary>
    private static void Search(
        LayoutModel model,
        PhysicsLayoutOptions options,
        IEdgeShapeBuilder shapes,
        SearchProgress tracker,
        CancellationToken cancellationToken)
    {
        var evaluator = new LayoutEvaluator(model, shapes, options);
        var simulation = new ForceSimulation(model, options, evaluator.BuildRoutes);
        var swaps = new CrossingSwapSearch(model, simulation, evaluator, options);
        var obstacles = new ObstacleSearch(model, simulation, evaluator, options);
        var relocations = new RelocationSearch(model, simulation, evaluator, options);
        var blocks = new BlockMoveSearch(model, simulation, evaluator, options);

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
            var annealed = new AnnealingSearch(model, simulation, evaluator, options).Run(bestScore, cancellationToken);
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

    /// <summary>
    /// Vrai si la disposition trouvée corrige des fautes prioritaires (chevauchements, liens sous une forme),
    /// ou, à fautes égales, réduit le coût pondéré d’au moins <see cref="PhysicsLayoutOptions.MinimumImprovement"/>.
    /// </summary>
    private bool IsWorthApplying(LayoutScore found, LayoutScore initial)
    {
        if (found.Overlaps != initial.Overlaps || found.EdgesThroughShapes != initial.EdgesThroughShapes)
            return found.IsBetterThan(initial);
        return found.Weighted <= initial.Weighted - _options.MinimumImprovement;
    }

    /// <summary>
    /// Coins supérieurs gauches des formes. L’éditeur garde des coordonnées positives : si une forme est passée
    /// en négatif, tout le diagramme est décalé du même vecteur, ce qui ne change pas la disposition.
    /// </summary>
    private static Dictionary<Guid, Point2D> ToPositions(LayoutModel model)
    {
        var left = Enumerable.Range(0, model.Count).Min(index => model.CenterX[index] - model.Width[index] / 2);
        var top = Enumerable.Range(0, model.Count).Min(index => model.CenterY[index] - model.Height[index] / 2);
        var shiftX = Math.Max(0, -left);
        var shiftY = Math.Max(0, -top);

        var positions = new Dictionary<Guid, Point2D>(model.Count);
        for (var index = 0; index < model.Count; index++)
        {
            positions[model.Nodes[index].Id] = new Point2D(
                model.CenterX[index] - model.Width[index] / 2 + shiftX,
                model.CenterY[index] - model.Height[index] / 2 + shiftY);
        }
        return positions;
    }
}
