using System.Windows;
using ArchiViewer.Presentation.CodeAnalysis;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Settings;
using ArchiViewer.UI.Views.CodeAnalysis;
using ArchiViewer.UI.Views.Settings;
using Microsoft.Win32;

namespace ArchiViewer.App.Services;

/// <summary>Boîtes de dialogue WPF, ouvertes au-dessus de la fenêtre principale.</summary>
public sealed class WpfDialogService : IDialogService
{
    /// <summary>Fenêtre active (un dialogue ouvert depuis un autre dialogue reste au-dessus de lui), sinon la fenêtre principale.</summary>
    private static Window? Owner =>
        Application.Current?.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive) ?? Application.Current?.MainWindow;

    public string? ShowOpenFile(string filter, string? title = null)
    {
        var dialog = new OpenFileDialog { Filter = filter };
        if (title is not null)
            dialog.Title = title;
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public string? ShowOpenFolder(string title)
    {
        var dialog = new OpenFolderDialog { Title = title };
        return dialog.ShowDialog(Owner) == true ? dialog.FolderName : null;
    }

    public string? ShowSaveFile(string filter, string defaultExtension, string? suggestedFileName = null)
    {
        var dialog = new SaveFileDialog { Filter = filter, DefaultExt = defaultExtension, AddExtension = true };
        if (suggestedFileName is not null)
            dialog.FileName = suggestedFileName;
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public bool Confirm(string message, string caption) =>
        Show(message, caption, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public bool? AskYesNoCancel(string message, string caption) =>
        Show(message, caption, MessageBoxButton.YesNoCancel, MessageBoxImage.Question) switch
        {
            MessageBoxResult.Yes => true,
            MessageBoxResult.No => false,
            _ => null
        };

    public void ShowError(string message, string caption) => Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Error);

    public void ShowWarning(string message, string caption) => Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Warning);

    public bool ShowSettings(SettingsViewModel settings)
    {
        var window = new SettingsWindow(settings);
        if (Owner is { IsLoaded: true } owner)
            window.Owner = owner;
        return window.ShowDialog() == true;
    }

    public bool ShowAnalysis(AnalysisDialogViewModel analysis)
    {
        var window = new AnalysisWindow(analysis);
        if (Owner is { IsLoaded: true } owner)
            window.Owner = owner;
        return window.ShowDialog() == true;
    }

    private static MessageBoxResult Show(string message, string caption, MessageBoxButton buttons, MessageBoxImage image) =>
        Owner is { IsLoaded: true } owner
            ? MessageBox.Show(owner, message, caption, buttons, image)
            : MessageBox.Show(message, caption, buttons, image);
}
