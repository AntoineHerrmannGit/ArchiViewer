namespace ArchiViewer.Persistence.Import;

/// <summary>Catalogue alimenté par les importateurs enregistrés.</summary>
public sealed class DiagramImporterCatalog : IDiagramImporterCatalog
{
    public DiagramImporterCatalog(IEnumerable<IDiagramImporter> importers)
    {
        Importers = importers.OrderBy(importer => importer.Order).ToArray();
        var duplicate = Importers.GroupBy(importer => importer.Id, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException($"Plusieurs importateurs portent l’identifiant « {duplicate.Key} ».", nameof(importers));
    }

    public IReadOnlyList<IDiagramImporter> Importers { get; }

    public IDiagramImporter Get(string id) =>
        Importers.FirstOrDefault(importer => string.Equals(importer.Id, id, StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException($"Aucun format d’import ne porte l’identifiant « {id} ».");
}
