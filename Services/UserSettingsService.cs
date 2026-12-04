using System.IO;
using System.Text.Json;

namespace ArchiViewer.Services;

internal sealed class UserSettingsService
{
    private readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ArchiViewer",
        "settings.json");

    public UserSettings Load()
    {
        if (!File.Exists(_settingsPath))
            return new UserSettings();

        UserSettings settings;
        try
        {
            settings = JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(_settingsPath))
                ?? throw new InvalidDataException("Le fichier de paramètres est vide.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Le fichier de paramètres n’est pas un JSON valide.", ex);
        }

        if (settings.DefaultTheme is not ("Light" or "Dark") ||
            string.IsNullOrWhiteSpace(settings.ApplicationFontFamily) ||
            string.IsNullOrWhiteSpace(settings.DiagramFontFamily))
            throw new InvalidDataException("Le fichier de paramètres contient des valeurs invalides.");

        return settings;
    }

    public void Save(UserSettings settings)
    {
        var directory = Path.GetDirectoryName(_settingsPath)
            ?? throw new InvalidOperationException("Le dossier des paramètres est introuvable.");
        Directory.CreateDirectory(directory);
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_settingsPath, json);
    }
}
