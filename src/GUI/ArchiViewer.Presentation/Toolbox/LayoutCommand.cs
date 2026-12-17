using ArchiViewer.Layout;
using ArchiViewer.Layout.Recording;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Menus;
using ArchiViewer.Presentation.Replay;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Toolbox;

/// <summary>
/// Commande « Optimiser le diagramme » : calcule la disposition en arrière-plan (l’interface reste réactive,
/// le diagramme est grisé et immuable pendant le calcul), puis l’applique en une seule entrée d’historique.
/// Elle reste désactivée si aucun moteur n’est enregistré ou si un traitement est déjà en cours.
/// <para>
/// <see cref="Command"/> utilise le moteur conseillé pour la nature du diagramme ; <see cref="ChooseCommand"/>
/// (le bouton) propose le choix du moteur dès qu’il y en a plusieurs.
/// </para>
/// <para>
/// Chaque optimisation est enregistrée (<see cref="DiagramViewModel.LastOptimization"/>), même sans meilleure
/// disposition ; <see cref="ReplayCommand"/> la rejoue.
/// </para>
/// </summary>
public sealed class LayoutCommand
{
    private readonly DiagramViewModel _diagram;
    private readonly ILayoutEngineCatalog _engines;
    private readonly IDialogService _dialogs;
    private readonly IReplayDiagramFactory _replays;
    private readonly IUiTimerFactory _timers;

    public LayoutCommand(
        DiagramViewModel diagram, ILayoutEngineCatalog engines, IDialogService dialogs, IReplayDiagramFactory replays,
        IUiTimerFactory timers)
    {
        _diagram = diagram;
        _engines = engines;
        _dialogs = dialogs;
        _replays = replays;
        _timers = timers;
        Command = new AsyncRelayCommand(OptimizeAsync, CanOptimize);
        ChooseCommand = new RelayCommand(Choose, CanOptimize);
        ReplayCommand = new RelayCommand(Replay, CanReplay);
        diagram.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DiagramViewModel.IsBusy))
            {
                Command.NotifyCanExecuteChanged();
                ChooseCommand.NotifyCanExecuteChanged();
            }
            if (e.PropertyName is nameof(DiagramViewModel.IsBusy) or nameof(DiagramViewModel.LastOptimization))
                ReplayCommand.NotifyCanExecuteChanged();
        };
    }

    /// <summary>« Visualiser l’optimisation » : rejoue la dernière optimisation de l’onglet.</summary>
    public RelayCommand ReplayCommand { get; }

    public const string ReplayToolTip = "Rejouer la dernière optimisation : ses étapes, et l’évolution du coût de chaque départ";

    /// <summary>Nom du traitement, affiché sous l’animation d’attente.</summary>
    public const string BusyTitle = "Optimisation du diagramme…";

    /// <summary>Optimise avec le moteur conseillé pour la nature du diagramme.</summary>
    public AsyncRelayCommand Command { get; }

    /// <summary>Bouton « Optimiser » : un seul moteur, il est lancé ; sinon, le choix est demandé à la vue.</summary>
    public RelayCommand ChooseCommand { get; }

    /// <summary>La vue affiche ces choix de moteur (menu sous le bouton).</summary>
    public event EventHandler<IReadOnlyList<MenuItemViewModel>>? EngineChoiceRequested;

    /// <summary>Un élément par moteur, dans l’ordre du catalogue ; le moteur conseillé est marqué.</summary>
    public IReadOnlyList<MenuItemViewModel> EngineChoices()
    {
        var recommended = _engines.RecommendedFor(_diagram.Editor.Document.Kind);
        return _engines.Engines.Select(engine => new MenuItemViewModel
        {
            Header = ReferenceEquals(engine, recommended) ? $"{engine.DisplayName} (conseillé)" : engine.DisplayName,
            Command = new AsyncRelayCommand(() => OptimizeAsync(engine))
        }).ToList();
    }

    public string ToolTip => _engines.Default is null
        ? "Aucun moteur de mise en page n’est disponible"
        : _engines.Engines.Count > 1
            ? "Réorganiser les formes ; le moteur conseillé pour la nature du diagramme est indiqué"
            : "Réorganiser les formes : liens attractifs, formes et groupes bien séparés, croisements réduits";

    private bool CanOptimize() => _engines.Default is not null && !_diagram.IsBusy;

    private bool CanReplay() => _diagram.LastOptimization is not null && !_diagram.IsBusy;

    private void Replay()
    {
        if (_diagram.LastOptimization is { } recorded)
            _diagram.OpenReplay(new ReplaySession(recorded, _replays.Create(), _timers));
    }

    private void Choose()
    {
        if (_engines.Engines.Count > 1 && EngineChoiceRequested is not null)
            EngineChoiceRequested(this, EngineChoices());
        else
            _ = Command.ExecuteAsync(null);
    }

    public Task OptimizeAsync() =>
        _engines.RecommendedFor(_diagram.Editor.Document.Kind) is { } engine ? OptimizeAsync(engine) : Task.CompletedTask;

    /// <summary>Optimise avec le moteur donné.</summary>
    public async Task OptimizeAsync(ILayoutEngine engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        if (_diagram.IsBusy)
            return;

        if (_diagram.Editor.Document.Nodes.Count < 2)
        {
            _diagram.Status.Message = "Ajoutez au moins deux formes pour optimiser le diagramme";
            return;
        }

        _diagram.CloseReplay();
        _diagram.FinishTitleEdit(commit: true);
        // Le calcul travaille sur une copie : le document vivant n’est jamais lu hors du fil de l’interface.
        var snapshot = _diagram.Editor.Document.Clone();
        // Courbes en direct sous le voile, oubliées à la fin du calcul (la relecture prend le relais).
        using var live = new LiveCostCurves(_timers);
        var recording = new LayoutRecording(Live: live);
        _diagram.LiveCurves = live;
        LayoutResult result;
        try
        {
            result = await _diagram.RunExclusiveAsync(BusyTitle,
                (token, progress) => engine.Compute(snapshot, token, new LayoutProgressReporter(progress), recording));
            if (_diagram.IsReleased)
                return;
            result.EnsureValidFor(_diagram.Editor.Document);
            _diagram.LastOptimization = result.Trace is { } trace ? new RecordedOptimization(trace, snapshot, engine.DisplayName) : null;
        }
        catch (OperationCanceledException)
        {
            if (!_diagram.IsReleased)
                _diagram.Status.Message = "Optimisation annulée : le diagramme n’a pas été modifié";
            return;
        }
        catch (LayoutException exception)
        {
            _dialogs.ShowError($"Impossible d’optimiser le diagramme : {exception.Message}", "ArchiViewer");
            return;
        }
        finally
        {
            if (ReferenceEquals(_diagram.LiveCurves, live))
                _diagram.LiveCurves = null;
        }

        if (result.Report is { IsImproved: false })
        {
            _diagram.Status.Message = "Aucune meilleure disposition trouvée : le diagramme n’a pas été modifié";
            return;
        }

        _diagram.Editor.ApplyLayout(result.NodePositions, result.EdgeRoutes, result.EdgeAnchors);
        _diagram.AfterEdit();
        _diagram.RequestRecenter();
        _diagram.Status.Message = Describe(result.Report);
    }

    /// <summary>
    /// Détail affiché sous la barre de progression : comment les défauts diminuent depuis le départ. Les
    /// croisements sont toujours montrés ; les chevauchements et les liens passant sous une forme, s’il y en a eu.
    /// Vide tant que le moteur n’a pas publié de défauts.
    /// </summary>
    public static string DescribeProgress(LayoutProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        if (progress.Initial is not { } initial)
            return string.Empty;

        var best = progress.Best ?? initial;
        var parts = new List<string> { $"Croisements de liens : {initial.Crossings} → {best.Crossings}" };
        if (initial.Superposed > 0 || best.Superposed > 0)
            parts.Add($"liens superposés : {initial.Superposed} → {best.Superposed}");
        if (initial.Overlaps > 0 || best.Overlaps > 0)
            parts.Add($"chevauchements : {initial.Overlaps} → {best.Overlaps}");
        if (initial.EdgesThroughShapes > 0 || best.EdgesThroughShapes > 0)
            parts.Add($"liens sous une forme : {initial.EdgesThroughShapes} → {best.EdgesThroughShapes}");
        return string.Join(" ; ", parts);
    }

    /// <summary>
    /// Message de la barre d’état : croisements avant et après, et l’évolution des chevauchements et des liens
    /// passant sous une forme quand il y en avait au départ (le moteur les élimine en priorité, quitte à accepter
    /// quelques croisements de plus) ; sinon, les défauts qui restent.
    /// </summary>
    public static string Describe(LayoutReport? report)
    {
        if (report is null)
            return "Diagramme optimisé — Ctrl+Z permet d’annuler";

        var changes = new List<string> { $"croisements de liens : {report.CrossingsBefore} → {report.CrossingsAfter}" };
        if (report.SuperposedBefore > 0)
            changes.Add($"liens superposés : {report.SuperposedBefore} → {report.SuperposedAfter}");
        if (report.OverlapsBefore > 0)
            changes.Add($"chevauchements : {report.OverlapsBefore} → {report.OverlapsAfter}");
        if (report.EdgesThroughShapesBefore > 0)
            changes.Add($"liens passant sous une forme : {report.EdgesThroughShapesBefore} → {report.EdgesThroughShapesAfter}");
        if (report.EdgesNearShapesBefore > 0)
            changes.Add($"liens trop près d’une forme : {report.EdgesNearShapesBefore} → {report.EdgesNearShapesAfter}");

        var message = $"Diagramme optimisé ({string.Join(" ; ", changes)})";
        if (report.SuperposedBefore == 0 && report.SuperposedAfter > 0)
            message += report.SuperposedAfter == 1 ? " ; 1 paire de liens reste superposée" : $" ; {report.SuperposedAfter} paires de liens restent superposées";
        if (report.OverlapsBefore == 0 && report.OverlapsAfter > 0)
            message += report.OverlapsAfter == 1 ? " ; 1 chevauchement subsiste" : $" ; {report.OverlapsAfter} chevauchements subsistent";
        if (report.EdgesThroughShapesBefore == 0 && report.EdgesThroughShapesAfter > 0)
            message += report.EdgesThroughShapesAfter == 1
                ? " ; 1 lien passe encore sous une forme"
                : $" ; {report.EdgesThroughShapesAfter} liens passent encore sous une forme";
        return message + " — Ctrl+Z permet d’annuler";
    }
}
