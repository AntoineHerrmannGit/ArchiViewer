using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Editing;

public sealed partial class DiagramEditor
{
    // ----- Nature et dépendances -----

    /// <summary>
    /// Change la nature du diagramme ; refusé (faux) si l’on passe en diagramme de dépendances alors qu’il contient
    /// une dépendance circulaire, alors indiquée par <paramref name="cycle"/>.
    /// </summary>
    public bool TrySetKind(DiagramKind kind, out DependencyCycle? cycle)
    {
        cycle = null;
        if (Document.Kind == kind)
            return true;

        if (kind == DiagramKind.Dependencies)
        {
            cycle = DependencyGraph.FindCycle(Document);
            if (cycle is not null)
                return false;
        }

        Document.Kind = kind;
        _pending.DocumentReplaced = true;
        Record();
        return true;
    }

    /// <summary>
    /// Dépendance circulaire qu’introduirait ce lien (nouveau, ou version modifiée d’un lien existant de même
    /// identifiant) dans un diagramme de dépendances ; null s’il n’en crée pas, ou si le diagramme est un dessin.
    /// </summary>
    public DependencyCycle? FindCycleWith(DiagramEdge candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (Document.Kind != DiagramKind.Dependencies)
            return null;

        var edges = Document.Edges.Where(edge => edge.Id != candidate.Id).Append(candidate).ToList();
        return DependencyGraph.FindCycle(new DiagramDocument { Nodes = Document.Nodes, Edges = edges });
    }
}
