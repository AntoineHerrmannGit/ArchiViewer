using System.Collections.ObjectModel;
using ArchiViewer.Analysis;
using ArchiViewer.Presentation.Shell;
using ArchiViewer.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Start;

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
