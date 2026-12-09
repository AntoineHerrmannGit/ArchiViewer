namespace ArchiViewer.Settings;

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
