namespace ArchiViewer.Persistence.Export;

/// <summary>Formats d’export disponibles, dans l’ordre du menu.</summary>
public interface IDiagramExporterCatalog
{
    IReadOnlyList<IDiagramExporter> Exporters { get; }

    /// <exception cref="KeyNotFoundException">Aucun format ne porte cet identifiant.</exception>
    IDiagramExporter Get(string id);
}
