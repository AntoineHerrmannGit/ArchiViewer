using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Editing.Layers;

/// <summary>
/// Plans partagés par les formes et les liens. Ordre d’empilement : plan croissant,
/// puis liens avant formes, puis ordre dans le document.
/// </summary>
public static class LayerOrdering
{
    /// <summary>Éléments du plus en arrière au plus en avant.</summary>
    public static List<LayerEntry> GetEntries(DiagramDocument document) =>
        document.Edges
            .Select((edge, index) => (Entry: new LayerEntry(edge.Id, true, edge.LayerOrder), Kind: 0, Index: index))
            .Concat(document.Nodes.Select((node, index) => (Entry: new LayerEntry(node.Id, false, node.LayerOrder), Kind: 1, Index: index)))
            .OrderBy(item => item.Entry.LayerOrder)
            .ThenBy(item => item.Kind)
            .ThenBy(item => item.Index)
            .Select(item => item.Entry)
            .ToList();

    /// <summary>Renumérote les plans de 0 à n-1 sans changer l’empilement ; renvoie vrai si un plan a changé.</summary>
    public static bool Normalize(DiagramDocument document) => Apply(document, GetEntries(document));

    /// <summary>Plan à donner à un nouvel élément pour qu’il soit au premier plan.</summary>
    public static int GetFrontLayerOrder(DiagramDocument document)
    {
        var maximum = GetEntries(document).Select(entry => entry.LayerOrder).DefaultIfEmpty(-1).Max();
        if (maximum >= int.MaxValue / 2)
        {
            Normalize(document);
            return document.Nodes.Count + document.Edges.Count;
        }

        return maximum + 1;
    }

    /// <summary>
    /// Déplace les éléments donnés, en gardant leur ordre relatif, à la position <paramref name="targetPosition"/>
    /// parmi les autres (<see cref="int.MaxValue"/> : premier plan). Renvoie vrai si l’empilement a changé.
    /// </summary>
    public static bool Move(DiagramDocument document, IEnumerable<LayerEntry> moving, int targetPosition)
    {
        var movingKeys = moving.Select(entry => entry.Key).ToHashSet();
        if (movingKeys.Count == 0)
            return false;

        var ordered = GetEntries(document);
        var movedEntries = ordered.Where(entry => movingKeys.Contains(entry.Key)).ToList();
        var remaining = ordered.Where(entry => !movingKeys.Contains(entry.Key)).ToList();
        var insertionIndex = targetPosition == int.MaxValue
            ? remaining.Count
            : Math.Clamp(targetPosition, 0, remaining.Count);
        remaining.InsertRange(insertionIndex, movedEntries);

        if (ordered.Select(entry => entry.Key).SequenceEqual(remaining.Select(entry => entry.Key)))
            return false;

        Apply(document, remaining);
        return true;
    }

    private static bool Apply(DiagramDocument document, IReadOnlyList<LayerEntry> entries)
    {
        var nodes = document.Nodes.ToDictionary(node => node.Id);
        var edges = document.Edges.ToDictionary(edge => edge.Id);
        var changed = false;
        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index];
            if (entry.IsEdge)
            {
                changed |= edges[entry.Id].LayerOrder != index;
                edges[entry.Id].LayerOrder = index;
            }
            else
            {
                changed |= nodes[entry.Id].LayerOrder != index;
                nodes[entry.Id].LayerOrder = index;
            }
        }
        return changed;
    }
}
