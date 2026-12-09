using ArchiViewer.Presentation.Shell;
using ArchiViewer.Settings;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Start;

/// <summary>Élément de la liste des fichiers récents : clic pour l’ouvrir, clic droit pour le retirer.</summary>
public sealed class RecentItemViewModel
{
    public RecentItemViewModel(RecentItem item, string kindLabel, MainWindowViewModel shell)
    {
        Item = item;
        KindLabel = kindLabel;
        var trimmed = item.Path.TrimEnd('\\', '/');
        Name = Path.GetFileName(trimmed);
        Location = Path.GetDirectoryName(trimmed) ?? string.Empty;
        OpenCommand = new AsyncRelayCommand(() => shell.OpenRecentAsync(item));
        RemoveCommand = new RelayCommand(() => shell.RemoveRecent(item));
    }

    public RecentItem Item { get; }
    public string Name { get; }
    public string Location { get; }

    /// <summary>« Diagramme » ou « Analyse .NET ».</summary>
    public string KindLabel { get; }

    public string Icon => Item.Kind == RecentItemKind.Analysis ? "⌕" : "▤";
    public string ToolTip => Item.Path;
    public AsyncRelayCommand OpenCommand { get; }
    public RelayCommand RemoveCommand { get; }
}
