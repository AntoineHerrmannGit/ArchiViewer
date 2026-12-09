using System.Collections.ObjectModel;
using ArchiViewer.Analysis;
using ArchiViewer.Presentation.Shell;
using ArchiViewer.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Start;

/// <summary>Tuile de la page d’accueil.</summary>
public sealed class StartActionViewModel(IStartAction action, MainWindowViewModel shell)
{
    public string Title => action.Title;
    public string Description => action.Description;
    public string Icon => action.Icon;
    public AsyncRelayCommand Command { get; } = new(() => action.ExecuteAsync(shell));
}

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

/// <summary>
/// Page d’accueil, affichée par tout onglet neuf : tuiles d’action puis fichiers récents. Elle est partagée par
/// les onglets ; ses actions portent sur l’onglet actif.
/// </summary>
public sealed class StartPageViewModel : ObservableObject
{
    public const string RemoveLabel = "Supprimer de la liste";

    private readonly MainWindowViewModel _shell;
    private readonly ICodeAnalyzerCatalog _analyzers;

    public StartPageViewModel(MainWindowViewModel shell, IEnumerable<IStartAction> actions, ICodeAnalyzerCatalog analyzers)
    {
        _shell = shell;
        _analyzers = analyzers;
        Actions = actions
            .Where(action => action.IsAvailable)
            .OrderBy(action => action.Order)
            .Select(action => new StartActionViewModel(action, shell))
            .ToArray();
    }

    public IReadOnlyList<StartActionViewModel> Actions { get; }

    public ObservableCollection<RecentItemViewModel> RecentItems { get; } = [];

    public bool HasRecentItems => RecentItems.Count > 0;

    /// <summary>Reconstruit la liste à partir des paramètres.</summary>
    public void Refresh(IReadOnlyList<RecentItem> items)
    {
        RecentItems.Clear();
        foreach (var item in items)
            RecentItems.Add(new RecentItemViewModel(item, KindLabel(item), _shell));
        OnPropertyChanged(nameof(HasRecentItems));
    }

    private string KindLabel(RecentItem item) =>
        item.Kind == RecentItemKind.Diagram
            ? "Diagramme"
            : $"Analyse {_analyzers.Find(item.AnalyzerId)?.Name ?? item.AnalyzerId}";
}
