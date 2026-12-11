using System.Text.Json;
using System.Text.Json.Serialization;
using ArchiViewer.Storage;

namespace ArchiViewer.Settings;

/// <summary>Paramètres stockés en JSON indenté ; validation stricte à la lecture.</summary>
public sealed class JsonUserSettingsStore(IFileStorage storage, UserSettingsLocation location) : IUserSettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters =
        {
            new AppThemeJsonConverter(),
            new DocumentTabPlacementJsonConverter(),
            new JsonStringEnumConverter<RecentItemKind>(namingPolicy: null, allowIntegerValues: false)
        }
    };

    public UserSettings Load()
    {
        if (!storage.Exists(location.FilePath))
            return new UserSettings();

        UserSettings settings;
        try
        {
            settings = JsonSerializer.Deserialize<UserSettings>(storage.ReadAllText(location.FilePath), Options)
                ?? throw new InvalidDataException("Le fichier de paramètres est vide.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("Le fichier de paramètres n’est pas un JSON valide.", exception);
        }

        if (!Enum.IsDefined(settings.DefaultTheme) ||
            string.IsNullOrWhiteSpace(settings.ApplicationFontFamily) ||
            string.IsNullOrWhiteSpace(settings.DiagramFontFamily) ||
            !Enum.IsDefined(settings.TabPlacement) ||
            settings.OpenTabs is null ||
            !settings.OpenTabs.All(tab => IsValid(tab) && (tab!.Kind != RecentItemKind.Analysis || tab.SnapshotId is not null)) ||
            settings.RecentItems is null ||
            !settings.RecentItems.All(IsValid) ||
            settings.AnalysisOptions is null ||
            settings.AnalysisOptions.Values.Any(options => options is null))
            throw new InvalidDataException("Le fichier de paramètres contient des valeurs invalides.");

        return settings;
    }

    private static bool IsValid(RecentItem? item) =>
        item is not null && Enum.IsDefined(item.Kind) && !string.IsNullOrWhiteSpace(item.Path) && item.Options is not null &&
        (item.Kind != RecentItemKind.Analysis || !string.IsNullOrWhiteSpace(item.AnalyzerId));

    public void Save(UserSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var directory = Path.GetDirectoryName(Path.GetFullPath(location.FilePath))
            ?? throw new InvalidOperationException("Le dossier des paramètres est introuvable.");
        Directory.CreateDirectory(directory);
        storage.WriteAllText(location.FilePath, JsonSerializer.Serialize(settings, Options));
    }
}
