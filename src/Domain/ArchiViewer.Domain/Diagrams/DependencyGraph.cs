namespace ArchiViewer.Domain.Diagrams;

/// <summary>
/// Graphe des dépendances porté par les liens d’un diagramme. Un lien fléché vers sa cible, ou sans flèche, fait
/// dépendre sa source de sa cible ; un lien à double flèche est une dépendance mutuelle, donc circulaire.
/// </summary>
public static class DependencyGraph
{
    /// <summary>Dépendances directes de chaque forme, dans l’ordre des liens.</summary>
    public static IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> Dependencies(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var dependencies = document.Nodes.ToDictionary(node => node.Id, _ => new List<Guid>());
        foreach (var edge in document.Edges)
        {
            if (!dependencies.ContainsKey(edge.SourceId) || !dependencies.ContainsKey(edge.TargetId))
                continue;

            dependencies[edge.SourceId].Add(edge.TargetId);
            if (edge.Direction == EdgeDirection.Both)
                dependencies[edge.TargetId].Add(edge.SourceId);
        }
        return dependencies.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<Guid>)pair.Value);
    }

    /// <summary>Première dépendance circulaire trouvée (parcours en profondeur dans l’ordre des formes), ou null.</summary>
    public static DependencyCycle? FindCycle(DiagramDocument document)
    {
        var dependencies = Dependencies(document);
        var nodes = document.Nodes.ToDictionary(node => node.Id);
        var state = new Dictionary<Guid, bool>(); // faux : en cours d’exploration ; vrai : terminé
        var path = new List<Guid>();

        List<Guid>? Visit(Guid id)
        {
            state[id] = false;
            path.Add(id);
            foreach (var dependency in dependencies[id])
            {
                if (!state.TryGetValue(dependency, out var done))
                {
                    if (Visit(dependency) is { } found)
                        return found;
                }
                else if (!done)
                {
                    return [.. path.Skip(path.IndexOf(dependency)), dependency];
                }
            }
            path.RemoveAt(path.Count - 1);
            state[id] = true;
            return null;
        }

        foreach (var node in document.Nodes)
        {
            if (!state.ContainsKey(node.Id) && Visit(node.Id) is { } cycle)
                return new DependencyCycle(cycle.Select(id => nodes[id]).ToList());
        }
        return null;
    }
}
