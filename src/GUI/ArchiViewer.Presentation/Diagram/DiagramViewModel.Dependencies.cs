using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Diagramme de dépendances : refus des liens qui fermeraient une dépendance circulaire.</summary>
public sealed partial class DiagramViewModel
{
    /// <summary>Message de refus d’un lien qui fermerait une dépendance circulaire.</summary>
    public static string CycleRefusedMessage(DependencyCycle cycle)
    {
        ArgumentNullException.ThrowIfNull(cycle);
        return $"Lien refusé : il créerait une dépendance circulaire ({cycle.Description})";
    }

    /// <summary>Change le sens d’un lien, ou signale dans la barre d’état la dépendance circulaire qu’il créerait.</summary>
    public bool TrySetEdgeDirection(Guid edgeId, EdgeDirection direction)
    {
        if (!Editor.Index.TryGetEdge(edgeId, out var edge))
            return false;

        var candidate = edge.Clone();
        candidate.Direction = direction;
        return TryEditEdge(candidate, () => Editor.SetEdgeDirection(edgeId, direction));
    }

    /// <summary>Applique une modification de lien, sauf si sa nouvelle version fermerait une dépendance circulaire.</summary>
    private bool TryEditEdge(DiagramEdge candidate, Func<bool> apply)
    {
        if (Editor.FindCycleWith(candidate) is { } cycle)
        {
            Status.Message = CycleRefusedMessage(cycle);
            return false;
        }
        return apply();
    }
}
