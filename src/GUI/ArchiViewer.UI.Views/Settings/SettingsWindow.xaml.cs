using System.Windows;
using ArchiViewer.Presentation.Settings;

namespace ArchiViewer.UI.Views.Settings;

/// <summary>Fenêtre des paramètres (liée à SettingsViewModel).</summary>
public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsViewModel settings)
    {
        InitializeComponent();
        DataContext = settings;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel settings)
            return;

        if (settings.TryAccept() is { } message)
        {
            MessageBox.Show(this, message, "Paramètres", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
    }
}
