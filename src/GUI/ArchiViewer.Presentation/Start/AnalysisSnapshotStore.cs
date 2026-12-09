using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Settings;
using ArchiViewer.Storage;

namespace ArchiViewer.Presentation.Start;

/// <summary>
/// États des diagrammes d’analyse mémorisés à leur fermeture, pour les reprendre depuis la page d’accueil.
/// Un état est un diagramme au format JSON habituel, rangé à côté des paramètres utilisateur.
/// </summary>
public interface IAnalysisSnapshotStore
{
    /// <exception cref="IOException">Écriture impossible.</exception>
    /// <exception cref="UnauthorizedAccessException">Accès refusé.</exception>
    void Save(Guid id, DiagramDocument document);

    /// <summary>État mémorisé, ou null s’il est absent ou illisible.</summary>
    DiagramDocument? Load(Guid id);

    /// <summary>Supprime l’état (sans erreur s’il n’existe pas).</summary>
    void Delete(Guid id);
}

/// <inheritdoc />
public sealed class AnalysisSnapshotStore(IDiagramSerializer serializer, IFileStorage storage, UserSettingsLocation location)
    : IAnalysisSnapshotStore
{
    public const string FolderName = "Analyses";

    /// <summary>Dossier des états : « Analyses » à côté du fichier de paramètres.</summary>
    public string Folder { get; } = Path.Combine(
        Path.GetDirectoryName(Path.GetFullPath(location.FilePath)) ?? string.Empty, FolderName);

    public string PathOf(Guid id) => Path.Combine(Folder, $"{id:N}.json");

    public void Save(Guid id, DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Directory.CreateDirectory(Folder);
        storage.WriteAllText(PathOf(id), serializer.Serialize(document));
    }

    public DiagramDocument? Load(Guid id)
    {
        var path = PathOf(id);
        try
        {
            return storage.Exists(path) ? serializer.Deserialize(storage.ReadAllText(path)) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return null;
        }
    }

    public void Delete(Guid id)
    {
        try
        {
            File.Delete(PathOf(id));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Un état orphelin ne gêne pas : il ne sera simplement plus proposé.
        }
    }
}
