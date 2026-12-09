using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Layout.Layered.Ranking;

/// <summary>
/// Étage de chaque forme : 0 sans dépendance, sinon un de plus que la plus haute de ses dépendances. Deux projets
/// dépendants l’un de l’autre, directement ou non, ne sont donc jamais au même étage.
/// </summary>
internal static class FloorAssignment
{
    /// <summary>Étages d’un diagramme sans dépendance circulaire.</summary>
    public static IReadOnlyDictionary<Guid, int> Compute(DiagramDocument document)
    {
        var dependencies = DependencyGraph.Dependencies(document);
        var floors = new Dictionary<Guid, int>();

        int Floor(Guid id)
        {
            if (floors.TryGetValue(id, out var known))
                return known;
            var floor = dependencies[id].Select(dependency => Floor(dependency) + 1).DefaultIfEmpty(0).Max();
            floors[id] = floor;
            return floor;
        }

        foreach (var node in document.Nodes)
            Floor(node.Id);
        return floors;
    }
}
