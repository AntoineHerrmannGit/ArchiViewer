namespace ArchiViewer.Persistence.Import;

/// <summary>Formats d’import disponibles, dans l’ordre du menu.</summary>
public interface IDiagramImporterCatalog
{
    IReadOnlyList<IDiagramImporter> Importers { get; }

    /// <exception cref="KeyNotFoundException">Aucun format ne porte cet identifiant.</exception>
    IDiagramImporter Get(string id);
}
