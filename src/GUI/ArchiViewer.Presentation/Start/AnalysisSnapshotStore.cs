using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Settings;
using ArchiViewer.Storage;

namespace ArchiViewer.Presentation.Start;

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
