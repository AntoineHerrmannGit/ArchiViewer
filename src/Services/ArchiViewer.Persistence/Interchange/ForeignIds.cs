namespace ArchiViewer.Persistence.Interchange;

/// <summary>
/// Identifiants d’un fichier d’un autre logiciel (« n0 », « A »…) traduits en identifiants du diagramme : un GUID est
/// gardé tel quel, tout autre identifiant reçoit un GUID neuf, toujours le même pour le même texte.
/// </summary>
public sealed class ForeignIds
{
    private readonly Dictionary<string, Guid> _ids = new(StringComparer.Ordinal);

    public Guid Get(string id)
    {
        if (_ids.TryGetValue(id, out var known))
            return known;

        var guid = Guid.TryParse(id, out var parsed) && parsed != Guid.Empty ? parsed : Guid.NewGuid();
        _ids[id] = guid;
        return guid;
    }

    public bool Contains(string id) => _ids.ContainsKey(id);
}
