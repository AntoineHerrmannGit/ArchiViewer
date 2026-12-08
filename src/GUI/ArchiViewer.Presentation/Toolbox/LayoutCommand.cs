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
        : "Réorganiser les formes pour réduire les croisements de liens";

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
        try
        {
            var result = engine.Compute(_diagram.Editor.Document.Clone());
            result.EnsureValidFor(_diagram.Editor.Document);
            _diagram.Editor.ApplyNodePositions(result.NodePositions);
        }
        catch (LayoutException exception)
        {
            _dialogs.ShowError($"Impossible d’optimiser le diagramme : {exception.Message}", "ArchiViewer");
            return;
        }

        _diagram.AfterEdit();
        _diagram.RequestRecenter();
        _diagram.Status.Message = "Diagramme optimisé — Ctrl+Z permet d’annuler";
    }
}
