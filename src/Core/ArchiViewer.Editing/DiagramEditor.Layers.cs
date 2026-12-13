using ArchiViewer.Editing.Layers;

namespace ArchiViewer.Editing;

public sealed partial class DiagramEditor
{
    // ----- Plans -----

    /// <summary>Formes et liens du plus en arrière au plus en avant.</summary>
    public IReadOnlyList<LayerEntry> GetLayerEntries() => LayerOrdering.GetEntries(Document);

    public bool MoveToFront(IEnumerable<LayerEntry> entries) => MoveToLayer(entries, int.MaxValue);

    public bool MoveToBack(IEnumerable<LayerEntry> entries) => MoveToLayer(entries, 0);

    /// <summary>Place les éléments à la position donnée de l’empilement.</summary>
    public bool MoveToLayer(IEnumerable<LayerEntry> entries, int position)
    {
        if (!LayerOrdering.Move(Document, entries, position))
            return false;

        _pending.LayersChanged = true;
        Record();
        return true;
    }
}
