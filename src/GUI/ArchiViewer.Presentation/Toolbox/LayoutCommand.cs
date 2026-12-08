using ArchiViewer.Layout;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Toolbox;

/// <summary>
/// Commande « Optimiser le diagramme » : applique le moteur de mise en page par défaut,
/// en une seule entrée d’historique. Elle reste désactivée si aucun moteur n’est enregistré.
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
        Command = new RelayCommand(Optimize, () => _engines.Default is not null);
    }

    public RelayCommand Command { get; }

    public string ToolTip => _engines.Default is null
        ? "Aucun moteur de mise en page n’est disponible"
        : "Réorganiser les formes : liens attractifs, formes et groupes bien séparés, croisements réduits";

    public void Optimize()
    {
        if (_engines.Default is not { } engine)
            return;

        if (_diagram.Editor.Document.Nodes.Count < 2)
        {
            _diagram.Status.Message = "Ajoutez au moins deux formes pour optimiser le diagramme";
            return;
        }

        _diagram.FinishTitleEdit(commit: true);
        LayoutResult result;
        try
        {
            result = engine.Compute(_diagram.Editor.Document.Clone());
            result.EnsureValidFor(_diagram.Editor.Document);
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

    /// <summary>Message de la barre d’état : croisements avant et après, défauts restants.</summary>
    public static string Describe(LayoutReport? report)
    {
        if (report is null)
            return "Diagramme optimisé — Ctrl+Z permet d’annuler";

        var message = $"Diagramme optimisé (croisements de liens : {report.CrossingsBefore} → {report.CrossingsAfter})";
        if (report.OverlapsAfter > 0)
            message += report.OverlapsAfter == 1 ? " ; 1 chevauchement subsiste" : $" ; {report.OverlapsAfter} chevauchements subsistent";
        if (report.EdgesThroughShapesAfter > 0)
            message += report.EdgesThroughShapesAfter == 1
                ? " ; 1 lien passe encore sous une forme"
                : $" ; {report.EdgesThroughShapesAfter} liens passent encore sous une forme";
        return message + " — Ctrl+Z permet d’annuler";
    }
}
