namespace ArchiViewer.Geometry.Edges;

/// <summary>
/// Ce que le dessin des liens a décidé : l’ordre des extrémités écartées sur chaque forme (dénouage compris) et le
/// chemin choisi pour chaque lien Manhattan automatique. Pendant un geste, cette mémoire est figée : les extrémités
/// gardent leur rang et les liens leur chemin, sans saut ; le dénouage et le choix des chemins reprennent au
/// relâchement.
/// </summary>
public sealed class EdgeLayoutMemory
{
    private readonly Dictionary<Guid, Dictionary<EdgeEndKey, (int Group, int Rank)>> _ranks;
    private readonly Dictionary<Guid, ManhattanPath> _paths;

    internal EdgeLayoutMemory(Dictionary<Guid, Dictionary<EdgeEndKey, (int Group, int Rank)>> ranks, Dictionary<Guid, ManhattanPath> paths)
    {
        _ranks = ranks;
        _paths = paths;
    }

    /// <summary>Rien de mémorisé : ordre ordinaire, tracés par défaut.</summary>
    public static EdgeLayoutMemory Empty { get; } = new([], []);

    /// <summary>Nombre de formes dont l’ordre des extrémités est mémorisé.</summary>
    public int OrderCount => _ranks.Count;

    /// <summary>Chemins choisis, par lien (les liens au tracé par défaut n’y sont pas).</summary>
    public IReadOnlyDictionary<Guid, ManhattanPath> Paths => _paths;

    /// <summary>
    /// Rangs mémorisés de <paramref name="ends"/> sur la forme <paramref name="nodeId"/>, ou null si elles n’étaient pas
    /// toutes dans un même groupe : elles reprennent alors l’ordre ordinaire.
    /// </summary>
    internal IReadOnlyList<int>? Ranks(Guid nodeId, IReadOnlyList<EdgeEndKey> ends)
    {
        if (!_ranks.TryGetValue(nodeId, out var ranks))
            return null;
        var result = new int[ends.Count];
        int? group = null;
        for (var index = 0; index < ends.Count; index++)
        {
            if (!ranks.TryGetValue(ends[index], out var entry) || (group is { } known && known != entry.Group))
                return null;
            group = entry.Group;
            result[index] = entry.Rank;
        }
        return result;
    }
}
