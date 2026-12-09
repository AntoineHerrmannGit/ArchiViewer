namespace ArchiViewer.Settings;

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
