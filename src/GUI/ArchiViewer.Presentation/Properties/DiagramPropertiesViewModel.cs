using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.Presentation.Properties;

/// <summary>
/// Propriétés du diagramme, affichées quand rien n’est sélectionné : sa nature (dessin ou dépendances), qui guide le
/// choix de l’optimiseur. Passer en diagramme de dépendances est refusé s’il contient une dépendance circulaire.
/// </summary>
public sealed class DiagramPropertiesViewModel(DiagramViewModel diagram) : PanelViewModel
{
    private DiagramKind _kind;

    public IReadOnlyList<Option<DiagramKind>> KindOptions => Labels.DiagramKinds;

    public DiagramKind Kind
    {
        get => _kind;
        set => Edit(ref _kind, value, ChangeKind);
    }

    /// <summary>Message de refus du passage en diagramme de dépendances.</summary>
    public static string CycleRefusedMessage(DependencyCycle cycle)
    {
        ArgumentNullException.ThrowIfNull(cycle);
        return $"Le diagramme reste un dessin : il contient une dépendance circulaire ({cycle.Description})";
    }

    protected override void OnRefresh()
    {
        var selection = diagram.Selection;
        IsVisible = selection.EdgeId is null && selection.NodeIds.Count == 0;
        Kind = diagram.Editor.Document.Kind;
    }

    private void ChangeKind(DiagramKind kind)
    {
        if (diagram.Editor.TrySetKind(kind, out var cycle))
        {
            diagram.AfterEdit($"Nature du diagramme : {Labels.DiagramKinds.First(option => option.Value == kind).Label}");
        }
        else
        {
            diagram.Status.Message = CycleRefusedMessage(cycle!);
            Refresh();
        }
    }
}
