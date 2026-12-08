namespace ArchiViewer.Settings;

/// <summary>Emplacement du fichier de paramètres.</summary>
public sealed record UserSettingsLocation(string FilePath)
{
    /// <summary>%AppData%\ArchiViewer\settings.json</summary>
    public static UserSettingsLocation Default { get; } = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ArchiViewer",
        "settings.json"));
}
