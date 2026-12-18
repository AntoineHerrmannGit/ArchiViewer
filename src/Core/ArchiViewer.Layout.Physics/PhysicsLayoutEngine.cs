using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Recording;
using ArchiViewer.Layout.Physics.Search;
using ArchiViewer.Layout.Physics.Starts;
using ArchiViewer.Layout.Recording;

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
public sealed partial class PhysicsLayoutEngine(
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
        IProgress<LayoutProgress>? progress = null,
        LayoutRecording? recording = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        var reference = LayoutModel.Build(document, labels);
        if (reference.Count < 2)
            return new LayoutResult(new Dictionary<Guid, Point2D>(), new LayoutReport(false, 0, 0, 0, 0));

        var baseline = LayoutBaseline.Measure(new LayoutEvaluator(reference, edgeShapes, _options));
        var plans = StartPlans(_options);
        var refinements = RefinementPlans(_options);
        var tracker = new SearchProgress(
            progress, plans.Count + refinements.Count, plans.Max(plan => plan.Options.Rounds) + 1, baseline.Faults);
        // Enregistrement facultatif : des pistes qui ne font que lire le modèle, sans effet sur le résultat.
        var tracks = recording is null ? null : new RecordedTracks(recording.Live);

        // 1. Recherche : plusieurs départs en parallèle, avec le tracé de recherche.
        var (found, startIndex) = SearchStarts(document, plans, tracker, tracks, cancellationToken);
        // 2. Affinage : départs locaux repris depuis la disposition trouvée, avec le tracé dessiné.
        var (refined, refinedScore, refinementIndex) = Refine(
            document, reference, found, refinements, tracker, tracks, StartId(startIndex), cancellationToken);
        // Points d’attache fixés : gardés, sauf ceux qui nuisent dans la disposition retenue.
        reference.Restore(refined);
        var bestScore = AnchorPruning.Apply(reference, refinedScore,
            () => new LayoutEvaluator(reference, edgeShapes, _options).Evaluate());
        var finishStart = tracks is null ? 0 : tracks.Max(track => track.Iteration);

        if (IsWorthApplying(bestScore, baseline.Score))
        {
            var finish = FinishTrack(tracks, RefinementId(refinementIndex), finishStart);
            finish?.Record(reference, RecordedStages.Retained, bestScore);
            var applied = Clear(reference, bestScore, baseline, progress, cancellationToken, finish, pullLinks: true);
            return WithTrace(applied, document, tracks, finish,
                [StartId(startIndex), RefinementId(refinementIndex), FinishId], recording, cancellationToken);
        }

        // Pas de meilleure disposition : la disposition de départ est seulement dégagée des liens qui frôlent une forme.
        var initial = LayoutModel.Build(document, labels);
        var kept = FinishTrack(tracks, null, finishStart);
        kept?.Record(initial, RecordedStages.Unchanged, baseline.Score);
        var result = Clear(initial, baseline.Score, baseline, progress, cancellationToken, kept, pullLinks: false);
        if (result.Report!.EdgesNearShapesAfter >= baseline.Near)
        {
            result = new LayoutResult(new Dictionary<Guid, Point2D>(), baseline.Unchanged());
            kept?.Record(LayoutModel.Build(document, labels), RecordedStages.Result, baseline.Score);
        }
        return WithTrace(result, document, tracks, kept, [FinishId], recording, cancellationToken);
    }

    /// <summary>
    /// Départs indépendants, calculés en parallèle avec le tracé de recherche, proche de la droite entre les centres
    /// (les heuristiques raisonnent sur cette droite) ; chacun est noté avec les réglages de référence. Renvoie la
    /// meilleure disposition et le rang de son départ.
    /// </summary>
    private (LayoutSnapshot Snapshot, int Index) SearchStarts(
        DiagramDocument document, IReadOnlyList<StartPlan> plans, SearchProgress tracker, RecordedTracks? tracks,
        CancellationToken cancellationToken)
    {
        var searchShapes = edgeShapes.SearchShapes;
        var outcomes = new (LayoutSnapshot Snapshot, LayoutScore Score)[plans.Count];
        var recorders = tracks is null
            ? null
            : plans.Select((plan, index) => new TrackRecorder(
                StartId(index), StartName(index, plan), LayoutTrackKind.Start, null, 0, tracks.Live, SearchMeasure))
                .ToArray();
        Parallel.For(0, plans.Count, new ParallelOptions { CancellationToken = cancellationToken }, index =>
        {
            var model = LayoutModel.Build(document, labels);
            GlobalStarts.Apply(model, plans[index].Options, plans[index].Kind);
            var recorder = recorders?[index];
            // Notée pour les courbes en direct, qui commencent ainsi au début du départ.
            recorder?.Record(model, RecordedStages.Start, new LayoutEvaluator(model, searchShapes, _options).Evaluate());
            StartSearch.Run(model, plans[index].Options, searchShapes, tracker, cancellationToken, recorder);
            outcomes[index] = (model.Snapshot(), new LayoutEvaluator(model, searchShapes, _options).Evaluate());
        });
        tracks?.AddRange(recorders!);
        var best = Best(outcomes);
        return (outcomes[best].Snapshot, best);
    }

    /// <summary>
    /// Affinage avec le tracé dessiné (extrémités sur le contour, liens écartés), pour juger le résultat sur ce que
    /// l’utilisateur verra : la disposition trouvée telle quelle, puis chaque départ local repris depuis elle.
    /// </summary>
    private (LayoutSnapshot Snapshot, LayoutScore Score, int Index) Refine(
        DiagramDocument document, LayoutModel reference, LayoutSnapshot found, IReadOnlyList<StartPlan> refinements,
        SearchProgress tracker, RecordedTracks? tracks, string parentId, CancellationToken cancellationToken)
    {
        var candidates = new (LayoutSnapshot Snapshot, LayoutScore Score)[refinements.Count + 1];
        reference.Restore(found);
        candidates[0] = (found, new LayoutEvaluator(reference, edgeShapes, _options).Evaluate());
        var first = tracks is null ? 0 : tracks.Max(track => track.Iteration);
        var recorders = tracks is null
            ? null
            : Enumerable.Range(0, candidates.Length)
                .Select(index => new TrackRecorder(
                    RefinementId(index), RefinementName(index), LayoutTrackKind.Refinement, parentId, first, tracks.Live,
                    DrawnMeasure))
                .ToArray();
        recorders?[0].Record(reference, RecordedStages.Found, candidates[0].Score);
        Parallel.For(0, refinements.Count, new ParallelOptions { CancellationToken = cancellationToken }, index =>
        {
            var model = LayoutModel.Build(document, labels);
            model.Restore(found);
            var recorder = recorders?[index + 1];
            recorder?.Record(model, RecordedStages.Found, candidates[0].Score);
            StartSearch.Run(model, refinements[index].Options, edgeShapes, tracker, cancellationToken, recorder);
            candidates[index + 1] = (model.Snapshot(), new LayoutEvaluator(model, edgeShapes, _options).Evaluate());
        });
        tracks?.AddRange(recorders!);
        var best = Best(candidates);
        return (candidates[best].Snapshot, candidates[best].Score, best);
    }

    /// <summary>
    /// 3. Finition : les formes frôlées par un lien en sont écartées, puis les liens trop longs sont raccourcis, chaque
    /// forme tirée par ses liens (<paramref name="pullLinks"/> : seulement pour une nouvelle disposition), sans ajouter
    /// de défaut ; résultat et bilan de la disposition du modèle.
    /// </summary>
    private LayoutResult Clear(
        LayoutModel model, LayoutScore score, LayoutBaseline baseline, IProgress<LayoutProgress>? progress,
        CancellationToken cancellationToken, TrackRecorder? recorder, bool pullLinks)
    {
        var (cleared, near, visible) = ClearanceSearch.Apply(model, score,
            () => new LayoutEvaluator(model, edgeShapes, _options), _options, cancellationToken, recorder);
        if (pullLinks && _options.PullLinks)
        {
            // Le tirage part de la disposition dégagée et n’ajoute aucun défaut : le dégagement reste acquis.
            cleared = LinkPullSearch.Apply(model, cleared,
                options => new LayoutEvaluator(model, edgeShapes, options), _options, cancellationToken, recorder);
            var evaluator = new LayoutEvaluator(model, edgeShapes, _options);
            var routes = evaluator.BuildRoutes();
            (near, visible) = (evaluator.FindEdgesNearShapes(routes).Count, evaluator.CountVisibleCrossings(routes));
        }
        recorder?.Record(model, RecordedStages.Result, cleared);
        progress?.Report(new LayoutProgress(1, baseline.Faults, SearchProgress.Faults(cleared)));
        return new LayoutResult(
            model.ToPositions(),
            new LayoutReport(true, baseline.VisibleCrossings, visible, cleared.Overlaps, cleared.EdgesThroughShapes,
                baseline.Score.Overlaps, baseline.Score.EdgesThroughShapes, baseline.Near, near,
                baseline.Score.Superposed, cleared.Superposed),
            EdgeAnchors: AnchorPruning.Kept(model));
    }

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
    /// Vrai si la disposition trouvée corrige des fautes prioritaires (liens superposés, chevauchements, liens sous une
    /// forme),
    /// ou, à fautes égales, réduit le coût pondéré d’au moins <see cref="PhysicsLayoutOptions.MinimumImprovement"/>.
    /// </summary>
    private bool IsWorthApplying(LayoutScore found, LayoutScore initial)
    {
        if (found.Superposed != initial.Superposed || found.Overlaps != initial.Overlaps ||
            found.EdgesThroughShapes != initial.EdgesThroughShapes)
            return found.IsBetterThan(initial);
        return found.Weighted <= initial.Weighted - _options.MinimumImprovement;
    }
}
