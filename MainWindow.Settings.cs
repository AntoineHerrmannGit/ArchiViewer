using ArchiViewer.Services;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace ArchiViewer;

public partial class MainWindow
{
    private void LoadUserSettings()
    {
        try
        {
            _userSettings = _userSettingsService.Load();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _userSettings = new UserSettings();
            MessageBox.Show(this,
                $"Impossible de lire les paramètres utilisateur. Les valeurs par défaut seront utilisées.\n\n{ex.Message}",
                "Paramètres", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ApplyUserSettings(UserSettings settings, bool refreshDiagram)
    {
        _userSettings = settings;
        FontFamily = new FontFamily(settings.ApplicationFontFamily);
        _diagramFontFamily = new FontFamily(settings.DiagramFontFamily);
        _isDarkMode = settings.DefaultTheme == "Dark";
        DarkModeMenuItem.IsChecked = _isDarkMode;
        ApplyTheme();
        DiagramCanvas.SetResourceReference(
            System.Windows.Controls.Panel.BackgroundProperty,
            settings.ShowCanvasGrid ? "GridBrush" : "ThemeCanvasSurfaceBrush");

        if (!refreshDiagram)
            return;

        UpdateNodeControls(_document.Nodes);
        foreach (var edge in _document.Edges)
            UpdateEdgeControl(edge);
    }

    private void SettingsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_userSettings) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            _userSettingsService.Save(dialog.UpdatedSettings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Impossible d’enregistrer les paramètres : {ex.Message}",
                "Paramètres", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        ApplyUserSettings(dialog.UpdatedSettings, refreshDiagram: true);
        StatusText.Text = "Paramètres enregistrés";
    }
}
