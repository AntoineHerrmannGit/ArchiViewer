using ArchiViewer.Layout;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Toolbox;

/// <summary>
/// Commande « Optimiser le diagramme » : calcule la disposition en arrière-plan (l’interface reste réactive,
/// le diagramme est grisé et immuable pendant le calcul), puis l’applique en une seule entrée d’historique.
/// Elle reste désactivée si aucun moteur n’est enregistré ou si un traitement est déjà en cours.
/// </summary>
public sealed class LayoutCommand
{
    private readonly DiagramViewModel _diagram;
    private readonly ILayoutEngineCatalog _engines;
    private readonly IDialogService _dialogs;

    public LayoutCommand(DiagramViewModel diagram, ILayoutEngineCatalog engines, IDialogService dialogs)
    {
        _diagram = diagram;
        _engines = engines;
        _dialogs = dialogs;
        Command = new AsyncRelayCommand(OptimizeAsync, () => _engines.Default is not null && !_diagram.IsBusy);
        diagram.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DiagramViewModel.IsBusy))
                Command.NotifyCanExecuteChanged();
        };
    }

    /// <summary>Nom du traitement, affiché sous l’animation d’attente.</summary>
    public const string BusyTitle = "Optimisation du diagramme…";

    public AsyncRelayCommand Command { get; }

    public string ToolTip => _engines.Default is null
        ? "Aucun moteur de mise en page n’est disponible"
        : "Réorganiser les formes : liens attractifs, formes et groupes bien séparés, croisements réduits";

    public async Task OptimizeAsync()
    {
        if (_engines.Default is not { } engine || _diagram.IsBusy)
            return;

        if (_diagram.Editor.Document.Nodes.Count < 2)
        {
            _diagram.Status.Message = "Ajoutez au moins deux formes pour optimiser le diagramme";
            return;
        }

        _diagram.FinishTitleEdit(commit: true);
        // Le calcul travaille sur une copie : le document vivant n’est jamais lu hors du fil de l’interface.
        var snapshot = _diagram.Editor.Document.Clone();
        LayoutResult result;
        try
        {
            result = await _diagram.RunExclusiveAsync(BusyTitle, token => engine.Compute(snapshot, token));
            if (_diagram.IsReleased)
                return;
            result.EnsureValidFor(_diagram.Editor.Document);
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

        if (result.Report is { IsImproved: false })
        {
            _diagram.Status.Message = "Aucune meilleure disposition trouvée : le diagramme n’a pas été modifié";
            return;
        }

        _diagram.Editor.ApplyNodePositions(result.NodePositions);
        _diagram.AfterEdit();
        _diagram.RequestRecenter();
        _diagram.Status.Message = Describe(result.Report);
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
        if (report.OverlapsBefore > 0)
            changes.Add($"chevauchements : {report.OverlapsBefore} → {report.OverlapsAfter}");
        if (report.EdgesThroughShapesBefore > 0)
            changes.Add($"liens passant sous une forme : {report.EdgesThroughShapesBefore} → {report.EdgesThroughShapesAfter}");

        var message = $"Diagramme optimisé ({string.Join(" ; ", changes)})";
        if (report.OverlapsBefore == 0 && report.OverlapsAfter > 0)
            message += report.OverlapsAfter == 1 ? " ; 1 chevauchement subsiste" : $" ; {report.OverlapsAfter} chevauchements subsistent";
        if (report.EdgesThroughShapesBefore == 0 && report.EdgesThroughShapesAfter > 0)
            message += report.EdgesThroughShapesAfter == 1
                ? " ; 1 lien passe encore sous une forme"
                : $" ; {report.EdgesThroughShapesAfter} liens passent encore sous une forme";
        return message + " — Ctrl+Z permet d’annuler";
    }
}
