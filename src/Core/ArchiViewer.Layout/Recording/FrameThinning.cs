namespace ArchiViewer.Layout.Recording;

/// <summary>
/// Choix des images gardées dans une piste. La première, la dernière, les images clés et la première de chaque étape
/// passent d’abord ; les places restantes sont réparties régulièrement entre les autres. S’il y a plus d’images
/// obligatoires que de places, elles sont elles-mêmes réparties régulièrement (la première et la dernière restent).
/// </summary>
public static class FrameThinning
{
    /// <summary>Indices des images gardées, dans l’ordre croissant.</summary>
    public static IReadOnlyList<int> Select(IReadOnlyList<FrameMark> marks, int maximum)
    {
        ArgumentNullException.ThrowIfNull(marks);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximum, 2);
        if (marks.Count <= maximum)
            return Enumerable.Range(0, marks.Count).ToArray();

        var required = new List<int>();
        var others = new List<int>();
        for (var index = 0; index < marks.Count; index++)
        {
            var isRequired = index == 0 || index == marks.Count - 1 || marks[index].IsKey
                || marks[index].Stage != marks[index - 1].Stage;
            (isRequired ? required : others).Add(index);
        }
        if (required.Count >= maximum)
            return Spread(required, maximum);
        return required.Concat(Spread(others, maximum - required.Count)).Order().ToArray();
    }

    /// <summary><paramref name="count"/> éléments répartis régulièrement, le premier et le dernier compris.</summary>
    private static IReadOnlyList<int> Spread(IReadOnlyList<int> items, int count)
    {
        if (count <= 0)
            return [];
        if (count >= items.Count)
            return items;
        if (count == 1)
            return [items[items.Count / 2]];
        return Enumerable.Range(0, count)
            .Select(rank => items[(int)Math.Round((double)rank * (items.Count - 1) / (count - 1))])
            .Distinct()
            .ToArray();
    }
}
