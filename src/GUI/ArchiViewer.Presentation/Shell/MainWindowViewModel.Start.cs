using ArchiViewer.Analysis;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Presentation.Documents;
using ArchiViewer.Presentation.Start;
using ArchiViewer.Settings;

namespace ArchiViewer.Presentation.Shell;

/// <summary>
/// Page d’accueil et fichiers récents. Un onglet neuf affiche l’accueil ; « Dessiner » le remplace par le canevas.
/// Les récents sont des diagrammes (rouverts depuis leur fichier) ou des analyses (reprises dans l’état de leur
/// dernière fermeture, mémorisé par <see cref="IAnalysisSnapshotStore"/>).
/// </summary>
public sealed partial class MainWindowViewModel
{
    private readonly ICodeAnalyzerCatalog _analyzers;
    private readonly IAnalysisSnapshotStore _snapshots;

    /// <summary>Page d’accueil, partagée par les onglets.</summary>
    public StartPageViewModel StartPage { get; }

    /// <summary>Vrai si l’onglet actif affiche la page d’accueil.</summary>
    public bool IsStartPageActive => ActiveDocument.ShowsStartPage;

    private void RaiseStartPageChanged()
    {
        OnPropertyChanged(nameof(IsStartPageActive));
        SaveCommand.NotifyCanExecuteChanged();
        SelectAllCommand.NotifyCanExecuteChanged();
        foreach (var item in ExportItems)
            item.Command.NotifyCanExecuteChanged();
    }

    /// <summary>« Dessiner » : l’onglet actif quitte l’accueil pour un canevas vierge.</summary>
    public void StartDrawing()
    {
        ActiveDocument.ShowsStartPage = false;
        Status.Message = "Nouveau diagramme";
    }

    /// <summary>Ouvre un élément récent : diagramme depuis son fichier, analyse dans son dernier état.</summary>
    public async Task OpenRecentAsync(RecentItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Kind == RecentItemKind.Diagram)
        {
            if (File.Exists(item.Path))
                OpenFile(item.Path);
            else
                OfferRemoval(item, $"Le diagramme « {item.Path} » est introuvable.");
            return;
        }

        await ResumeAnalysisAsync(item);
    }

    /// <summary>Retire un élément de la liste (le fichier lui-même n’est pas touché).</summary>
    public void RemoveRecent(RecentItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        UpdateRecent(RecentItems.Remove(_settings.RecentItems, item), [item]);
        Status.Message = $"Retiré des fichiers récents : {Path.GetFileName(item.Path.TrimEnd('\\', '/'))}";
    }

    private void OfferRemoval(RecentItem item, string message)
    {
        if (_dialogs.Confirm($"{message}\n\nLe retirer de la liste des fichiers récents ?", Caption))
            RemoveRecent(item);
    }

    /// <summary>Place l’élément en tête des récents.</summary>
    private void RememberRecent(RecentItem item)
    {
        var (items, evicted) = RecentItems.Push(_settings.RecentItems, item);
        UpdateRecent(items, evicted);
    }

    /// <summary>Mémorise la liste ; les états des analyses retirées sont supprimés s’ils ne servent plus.</summary>
    private void UpdateRecent(IReadOnlyList<RecentItem> items, IEnumerable<RecentItem> removed)
    {
        foreach (var item in removed)
        {
            if (item.SnapshotId is { } id && !IsSnapshotInUse(id) && !items.Any(kept => kept.SnapshotId == id))
                _snapshots.Delete(id);
        }

        if (items.SequenceEqual(_settings.RecentItems))
            return;

        _settings = _settings with { RecentItems = items };
        StartPage.Refresh(items);
        try
        {
            _settingsStore.Save(_settings);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowWarning($"La liste des fichiers récents n’a pas pu être mémorisée : {exception.Message}", Caption);
        }
    }

    private bool IsSnapshotInUse(Guid id) => Documents.Any(document => document.Analysis?.SnapshotId == id);

    private static RecentItem ToRecent(AnalysisOrigin origin) => new()
    {
        Kind = RecentItemKind.Analysis,
        Path = origin.SourcePath,
        AnalyzerId = origin.AnalyzerId,
        Options = origin.Options,
        SnapshotId = origin.SnapshotId
    };

    /// <summary>
    /// Mémorise l’état d’un diagramme d’analyse (fermeture, enregistrement, sortie de l’application) ; avec
    /// <paramref name="moveToTop"/>, l’analyse passe aussi en tête des récents.
    /// </summary>
    private void RememberAnalysisState(DocumentViewModel document, bool moveToTop, bool quiet = false)
    {
        if (document.Analysis is not { } origin || document.ShowsStartPage || document.Diagram.IsBusy)
            return;

        if (!TrySaveSnapshot(origin, document, quiet))
            return;
        if (moveToTop)
            RememberRecent(ToRecent(origin));
    }

    private bool TrySaveSnapshot(AnalysisOrigin origin, DocumentViewModel document, bool quiet = false)
    {
        try
        {
            _snapshots.Save(origin.SnapshotId, document.Diagram.Editor.Document);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            if (!quiet)
                _dialogs.ShowWarning($"L’état de l’analyse « {document.Title} » n’a pas pu être mémorisé : {exception.Message}", Caption);
            return false;
        }
    }

    /// <summary>Onglet qui reçoit un nouveau contenu : l’onglet actif s’il est vierge, sinon un nouvel onglet à sa droite.</summary>
    private DocumentViewModel TargetDocument()
    {
        if (ActiveDocument.IsPristine)
            return ActiveDocument;

        var document = AddDocument(Documents.IndexOf(ActiveDocument) + 1);
        ActiveDocument = document;
        return document;
    }

    /// <summary>Affiche l’état mémorisé d’une analyse dans l’onglet actif s’il est vierge, sinon dans un nouvel onglet.</summary>
    private DocumentViewModel ShowSnapshot(ICodeAnalyzer analyzer, RecentItem item, Guid snapshotId, DiagramDocument snapshot)
    {
        Diagram.FinishTitleEdit(commit: true);
        var document = TargetDocument();
        document.Diagram.ShowDocument(snapshot);
        document.ShowsStartPage = false;
        document.Analysis = new AnalysisOrigin(analyzer.Id, item.Path, item.Options, snapshotId);
        ActiveDocument = document;
        return document;
    }

    /// <summary>
    /// Démarrage : rouvre l’onglet d’une analyse dans son état à la fermeture, sans relancer l’analyse. Si cet état
    /// ou le langage a disparu, l’onglet n’est pas rouvert et la barre d’état le signale.
    /// </summary>
    private DocumentViewModel? RestoreAnalysisTab(RecentItem tab)
    {
        var name = Path.GetFileName(tab.Path.TrimEnd('\\', '/'));
        if (_analyzers.Find(tab.AnalyzerId) is not { } analyzer)
        {
            Status.Message = $"Analyse non rouverte : {name} (langage indisponible)";
            return null;
        }
        if (FindAnalysisDocument(analyzer.Id, tab.Path) is { } open)
            return open;
        if (tab.SnapshotId is not { } id || _snapshots.Load(id) is not { } snapshot)
        {
            Status.Message = $"Analyse non rouverte : {name} (état introuvable)";
            return null;
        }

        var document = ShowSnapshot(analyzer, tab, id, snapshot);
        Status.Message = $"Analyse rouverte : {name}";
        return document;
    }

    private DocumentViewModel? FindAnalysisDocument(string analyzerId, string sourcePath) =>
        Documents.FirstOrDefault(document =>
            document.Analysis is { } origin && origin.AnalyzerId == analyzerId && SamePath(origin.SourcePath, sourcePath));

    /// <summary>
    /// Reprend une analyse récente : son onglet s’il est ouvert, sinon son état mémorisé ; à défaut (état perdu),
    /// l’analyse est relancée avec les mêmes options.
    /// </summary>
    private async Task ResumeAnalysisAsync(RecentItem item)
    {
        var name = Path.GetFileName(item.Path.TrimEnd('\\', '/'));
        if (_analyzers.Find(item.AnalyzerId) is not { } analyzer)
        {
            OfferRemoval(item, $"L’analyse de « {name} » n’est pas disponible dans cette version d’ArchiViewer.");
            return;
        }

        if (FindAnalysisDocument(analyzer.Id, item.Path) is { } open)
        {
            ActiveDocument = open;
            Status.Message = $"Déjà ouvert : {open.Title}";
            return;
        }

        if (item.SnapshotId is { } id && _snapshots.Load(id) is { } snapshot)
        {
            ShowSnapshot(analyzer, item, id, snapshot);
            RememberRecent(item);
            RememberDocuments();
            Status.Message = $"Analyse reprise : {name} (état à la dernière fermeture)";
            return;
        }

        if (!analyzer.Accepts(item.Path) || !(File.Exists(item.Path) || Directory.Exists(item.Path)))
        {
            OfferRemoval(item, $"La source « {item.Path} » est introuvable.");
            return;
        }

        await RunAnalysisAsync(
            new CodeAnalysis.AnalysisRequest(analyzer, item.Path, item.Options, _settings.OptimizeAfterAnalysis),
            target: null, item.SnapshotId);
    }
}
