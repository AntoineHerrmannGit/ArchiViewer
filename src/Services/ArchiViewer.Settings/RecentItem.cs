namespace ArchiViewer.Settings;

/// <summary>Nature d’un élément récent.</summary>
public enum RecentItemKind
{
    /// <summary>Fichier de diagramme (.json).</summary>
    Diagram,

    /// <summary>Source analysée (solution .NET…), reprise dans l’état de sa dernière fermeture.</summary>
    Analysis
}

/// <summary>
/// Élément de la liste des fichiers récents de la page d’accueil. Pour une analyse, l’état du diagramme à la
/// dernière fermeture est conservé à part (<see cref="SnapshotId"/>), avec le langage et les options utilisés.
/// </summary>
public sealed record RecentItem
{
    public RecentItemKind Kind { get; init; }

    /// <summary>Fichier du diagramme, ou source analysée.</summary>
    public string Path { get; init; } = string.Empty;

    /// <summary>Langage d’analyse (analyse seulement).</summary>
    public string? AnalyzerId { get; init; }

    /// <summary>Options de l’analyse (analyse seulement).</summary>
    public IReadOnlyDictionary<string, string> Options { get; init; } = new Dictionary<string, string>();

    /// <summary>État du diagramme mémorisé à la dernière fermeture (analyse seulement), ou null.</summary>
    public Guid? SnapshotId { get; init; }

    public static RecentItem ForDiagram(string path) => new() { Kind = RecentItemKind.Diagram, Path = path };

    /// <summary>Même fichier ou même source analysée par le même langage (casse des chemins ignorée).</summary>
    public bool IsSameEntry(RecentItem other) =>
        Kind == other.Kind && AnalyzerId == other.AnalyzerId &&
        string.Equals(Normalize(Path), Normalize(other.Path), StringComparison.OrdinalIgnoreCase);

    public bool Equals(RecentItem? other) =>
        other is not null && Kind == other.Kind && Path == other.Path && AnalyzerId == other.AnalyzerId &&
        SnapshotId == other.SnapshotId && SettingsEquality.Equal(Options, other.Options);

    public override int GetHashCode() => HashCode.Combine(Kind, Path, AnalyzerId, SnapshotId);

    private static string Normalize(string path)
    {
        try
        {
            return System.IO.Path.GetFullPath(path);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return path;
        }
    }
}

/// <summary>Liste des éléments récents : le plus récent en premier, sans doublon, bornée.</summary>
public static class RecentItems
{
    public const int MaximumCount = 10;

    /// <summary>Place l’élément en tête (en remplaçant l’entrée équivalente) ; renvoie aussi les éléments évincés.</summary>
    public static (IReadOnlyList<RecentItem> Items, IReadOnlyList<RecentItem> Evicted) Push(IReadOnlyList<RecentItem> items, RecentItem item)
    {
        var others = items.Where(existing => !existing.IsSameEntry(item)).ToList();
        var replaced = items.Where(existing => existing.IsSameEntry(item) && existing.SnapshotId != item.SnapshotId).ToList();
        var updated = new List<RecentItem> { item };
        updated.AddRange(others.Take(MaximumCount - 1));
        return (updated, [.. replaced, .. others.Skip(MaximumCount - 1)]);
    }

    public static IReadOnlyList<RecentItem> Remove(IReadOnlyList<RecentItem> items, RecentItem item) =>
        items.Where(existing => !existing.IsSameEntry(item)).ToList();
}

/// <summary>Égalité par contenu des collections des paramètres.</summary>
internal static class SettingsEquality
{
    public static bool Equal(IReadOnlyDictionary<string, string>? first, IReadOnlyDictionary<string, string>? second) =>
        ReferenceEquals(first, second) ||
        (first is not null && second is not null && first.Count == second.Count &&
         first.All(pair => second.TryGetValue(pair.Key, out var value) && value == pair.Value));

    public static bool Equal(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? first,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? second) =>
        ReferenceEquals(first, second) ||
        (first is not null && second is not null && first.Count == second.Count &&
         first.All(pair => second.TryGetValue(pair.Key, out var value) && Equal(pair.Value, value)));
}
