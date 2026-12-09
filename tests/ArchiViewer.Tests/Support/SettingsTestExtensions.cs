using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Settings;

namespace ArchiViewer.Tests.Support;

/// <summary>Raccourcis de test pour les options du dialogue des paramètres.</summary>
internal static class SettingsTestExtensions
{
    public static Option<AppTheme> ThemeOptionsDark(this ArchiViewer.Presentation.Settings.SettingsViewModel _) =>
        ArchiViewer.Presentation.Settings.SettingsViewModel.ThemeOptions.Single(option => option.Value == AppTheme.Dark);
}
