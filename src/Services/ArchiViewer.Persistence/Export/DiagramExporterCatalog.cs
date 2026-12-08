namespace ArchiViewer.Persistence.Export;

/// <summary>Catalogue alimenté par les exportateurs enregistrés.</summary>
public sealed class DiagramExporterCatalog : IDiagramExporterCatalog
{
    public DiagramExporterCatalog(IEnumerable<IDiagramExporter> exporters)
    {
        Exporters = exporters.OrderBy(exporter => exporter.Order).ToArray();
        var duplicate = Exporters.GroupBy(exporter => exporter.Id, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException($"Plusieurs exportateurs portent l’identifiant « {duplicate.Key} ».", nameof(exporters));
    }

    public IReadOnlyList<IDiagramExporter> Exporters { get; }

    public IDiagramExporter Get(string id) =>
        Exporters.FirstOrDefault(exporter => string.Equals(exporter.Id, id, StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException($"Aucun format d’export ne porte l’identifiant « {id} ».");
}
