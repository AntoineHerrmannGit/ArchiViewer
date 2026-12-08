using ArchiViewer.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArchiViewer.Settings;

/// <summary>Enregistrement des paramètres utilisateur.</summary>
public static class SettingsServiceCollectionExtensions
{
    /// <summary>Enregistre le stockage JSON des paramètres, à l’emplacement donné ou dans %AppData%\ArchiViewer.</summary>
    public static IServiceCollection AddArchiViewerSettings(this IServiceCollection services, string? settingsFilePath = null)
    {
        services.AddArchiViewerStorage();
        services.TryAddSingleton(settingsFilePath is null ? UserSettingsLocation.Default : new UserSettingsLocation(settingsFilePath));
        services.TryAddSingleton<IUserSettingsStore, JsonUserSettingsStore>();
        return services;
    }
}
