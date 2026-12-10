using System.Collections.ObjectModel;
using ArchiViewer.Analysis;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Import;
using ArchiViewer.Persistence.Files;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Documents;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Properties;
using ArchiViewer.Presentation.Settings;
using ArchiViewer.Presentation.Start;
using ArchiViewer.Presentation.Toolbox;
using ArchiViewer.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Shell;

/// <summary>
/// Fenêtre principale : documents ouverts dans des onglets, fichiers, historique, affichage, paramètres
/// et barre d’état. Il y a toujours au moins un onglet ; les commandes portent sur l’onglet actif.
/// Un onglet neuf affiche la page d’accueil (voir <c>MainWindowViewModel.Start.cs</c>) ; l’analyse du code est
/// dans <c>MainWindowViewModel.Analysis.cs</c>.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    public const string DiagramFileFilter = "Diagramme ArchiViewer (*.json)|*.json";
    public const string OpenFileFilter = "Diagramme ArchiViewer (*.json)|*.json|Tous les fichiers|*.*";
    public const string UntitledDocumentTitle = DocumentViewModel.UntitledDocumentTitle;
    private const string Caption = "ArchiViewer";

    private readonly IDocumentFactory _documentFactory;
    private readonly IDiagramFileService _files;
    private readonly IUserSettingsStore _settingsStore;
    private readonly IDialogService _dialogs;
    private readonly IThemeService _theme;
    private readonly IFontCatalog _fonts;
    private UserSettings _settings = new();
    private DocumentViewModel _activeDocument;
    private bool _isTipsOpen;

    public MainWindowViewModel(
        IDocumentFactory documentFactory,
        DiagramAppearance appearance,
        StatusBarViewModel status,
        IDiagramFileService files,
        IDiagramExporterCatalog exporters,
        IDiagramImporterCatalog importers,
        IEnumerable<IDiagramImageExporter> imageExporters,
        IUserSettingsStore settingsStore,
        IDialogService dialogs,
        IThemeService theme,
        IFontCatalog fonts,
        IEnumerable<IStartAction> startActions,
        ICodeAnalyzerCatalog analyzers,
        IAnalysisSnapshotStore snapshots)
    {
        _documentFactory = documentFactory;
        Appearance = appearance;
        Status = status;
        _files = files;
        _settingsStore = settingsStore;
        _dialogs = dialogs;
        _theme = theme;
        _fonts = fonts;
        _analyzers = analyzers;
        _snapshots = snapshots;
        StartPage = new StartPageViewModel(this, startActions, analyzers);

        NewCommand = new RelayCommand(New);
        OpenCommand = new RelayCommand(Open);
        SaveCommand = new RelayCommand(Save, () => !IsStartPageActive);
        AnalyzeCodeCommand = new AsyncRelayCommand(AnalyzeCodeAsync, () => _analyzers.Analyzers.Count > 0);
        ShowStatusDetailsCommand = new RelayCommand(ShowStatusDetails);
        CloseCommand = new RelayCommand(() => Close(ActiveDocument));
        NextDocumentCommand = new RelayCommand(() => ActivateRelative(1));
        PreviousDocumentCommand = new RelayCommand(() => ActivateRelative(-1));
        UndoCommand = new RelayCommand(() => Diagram.Undo(), () => Diagram.Editor.CanUndo && !Diagram.IsBusy);
        RedoCommand = new RelayCommand(() => Diagram.Redo(), () => Diagram.Editor.CanRedo && !Diagram.IsBusy);
        SelectAllCommand = new RelayCommand(() => Diagram.SelectAll(), () => !IsStartPageActive && Diagram.CanSelectAll);
        ToggleDarkModeCommand = new RelayCommand(ToggleDarkMode);
        OpenSettingsCommand = new RelayCommand(OpenSettings);
        ShowTipsCommand = new RelayCommand(() => IsTipsOpen = true);
        CloseTipsCommand = new RelayCommand(() => IsTipsOpen = false);
        SetTabPlacementCommand = new RelayCommand<DocumentTabPlacement>(SetTabPlacement);

        ImportItems = importers.Importers
            .Select(importer => new ExportMenuItem($"Depuis _{importer.FormatName}…", new RelayCommand(() => _ = ImportAsync(importer))))
            .ToArray();

        ExportItems =
        [
            .. exporters.Exporters.Select(exporter => new ExportMenuItem(
                $"Exporter en _{exporter.FormatName}…", new RelayCommand(() => Export(exporter), () => !IsStartPageActive))),
            .. imageExporters.Select(exporter => new ExportMenuItem(
                $"Exporter en _{exporter.FormatName}…", new RelayCommand(() => ExportImage(exporter), () => !IsStartPageActive)))
        ];

        _activeDocument = AddDocument();
        _activeDocument.IsActive = true;
    }

    /// <summary>Documents ouverts, dans l’ordre des onglets.</summary>
    public ObservableCollection<DocumentViewModel> Documents { get; } = [];

    /// <summary>Onglet affiché ; les commandes, la boîte à outils et les propriétés portent sur lui.</summary>
    public DocumentViewModel ActiveDocument
    {
        get => _activeDocument;
        set
        {
            if (value is null || ReferenceEquals(value, _activeDocument) || !Documents.Contains(value))
                return;

            _activeDocument.Diagram.FinishTitleEdit(commit: true);
            _activeDocument.IsActive = false;
            _activeDocument = value;
            value.IsActive = true;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Diagram));
            OnPropertyChanged(nameof(Properties));
            OnPropertyChanged(nameof(Toolbox));
            OnPropertyChanged(nameof(CurrentFile));
            OnPropertyChanged(nameof(DocumentTitle));
            RefreshEditCommands();
            RaiseStartPageChanged();
        }
    }

    public DiagramViewModel Diagram => ActiveDocument.Diagram;
    public PropertiesViewModel Properties => ActiveDocument.Properties;
    public ToolboxViewModel Toolbox => ActiveDocument.Toolbox;
    public StatusBarViewModel Status { get; }
    public DiagramAppearance Appearance { get; }

    public RelayCommand NewCommand { get; }
    public RelayCommand OpenCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CloseCommand { get; }
    public RelayCommand NextDocumentCommand { get; }
    public RelayCommand PreviousDocumentCommand { get; }
    public RelayCommand UndoCommand { get; }
    public RelayCommand RedoCommand { get; }

    /// <summary>Édition › Tout sélectionner (Ctrl+A) : toutes les formes du diagramme de l’onglet actif.</summary>
    public RelayCommand SelectAllCommand { get; }
    public RelayCommand ToggleDarkModeCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }
    public RelayCommand ShowTipsCommand { get; }
    public RelayCommand CloseTipsCommand { get; }
    public RelayCommand<DocumentTabPlacement> SetTabPlacementCommand { get; }
    public AsyncRelayCommand AnalyzeCodeCommand { get; }
    public RelayCommand ShowStatusDetailsCommand { get; }

    /// <summary>Positions proposées pour la barre d’onglets.</summary>
    public IReadOnlyList<Option<DocumentTabPlacement>> TabPlacementOptions => Labels.TabPlacements;

    /// <summary>Formats d’export : texte (catalogue) puis images.</summary>
    public IReadOnlyList<ExportMenuItem> ExportItems { get; }

    /// <summary>Fichier du document actif, ou null s’il n’a jamais été enregistré.</summary>
    public string? CurrentFile => ActiveDocument.FilePath;

    /// <summary>Nom du document actif, affiché dans la barre d’état.</summary>
    public string DocumentTitle => ActiveDocument.Title;

    /// <summary>Position de la barre d’onglets.</summary>
    public DocumentTabPlacement TabPlacement => _settings.TabPlacement;

    public bool IsTipsOpen
    {
        get => _isTipsOpen;
        set => SetProperty(ref _isTipsOpen, value);
    }

    public UserSettings Settings => _settings;

    /// <summary>Démarrage : lit et applique les paramètres, puis rouvre les documents de la session précédente.</summary>
    public void Initialize()
    {
        try
        {
            _settings = _settingsStore.Load();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _settings = new UserSettings();
            _dialogs.ShowWarning(
                $"Impossible de lire les paramètres utilisateur. Les valeurs par défaut seront utilisées.\n\n{exception.Message}",
                "Paramètres");
        }

        ApplySettings(_settings);
        OnPropertyChanged(nameof(TabPlacement));
        StartPage.Refresh(_settings.RecentItems);

        // Sans onglets mémorisés, le dernier document ouvert est rouvert seul.
        var tabs = _settings.OpenTabs.Count > 0
            ? _settings.OpenTabs
            : string.IsNullOrWhiteSpace(_settings.LastDocumentPath) ? [] : [RecentItem.ForDiagram(_settings.LastDocumentPath)];
        var activeIndex = _settings.OpenTabs.Count > 0 ? _settings.ActiveTabIndex : 0;
        DocumentViewModel? activeDocument = null;
        for (var index = 0; index < tabs.Count; index++)
        {
            var document = RestoreTab(tabs[index]);
            if (document is not null && index == activeIndex)
                activeDocument = document;
        }

        if (activeDocument is not null)
            ActiveDocument = activeDocument;
        if (tabs.Count > 0)
            RememberDocuments();
    }

    /// <summary>Rouvre un onglet de la session précédente : un diagramme depuis son fichier, une analyse dans son état mémorisé.</summary>
    private DocumentViewModel? RestoreTab(RecentItem tab) =>
        tab.Kind == RecentItemKind.Diagram
            ? FindDocument(tab.Path) ?? OpenInNewTab(tab.Path)
            : RestoreAnalysisTab(tab);

    // ----- Onglets -----

    /// <summary>Met à jour Annuler, Rétablir et Tout sélectionner (historique, onglet actif ou état occupé changés).</summary>
    private void RefreshEditCommands()
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
        SelectAllCommand.NotifyCanExecuteChanged();
    }

    private DocumentViewModel AddDocument(int? index = null)
    {
        var document = _documentFactory.Create();
        document.CloseRequested += (_, _) => Close(document);
        document.Diagram.Editor.HistoryChanged += (_, _) =>
        {
            if (!ReferenceEquals(document, ActiveDocument))
                return;
            RefreshEditCommands();
        };
        document.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(DocumentViewModel.ShowsStartPage) or nameof(DocumentViewModel.Title) &&
                ReferenceEquals(document, ActiveDocument))
            {
                RaiseStartPageChanged();
                OnPropertyChanged(nameof(DocumentTitle));
            }
        };
        document.Diagram.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(DiagramViewModel.IsBusy) || !ReferenceEquals(document, ActiveDocument))
                return;
            RefreshEditCommands();
        };
        Documents.Insert(index ?? Documents.Count, document);
        return document;
    }

    /// <summary>Ferme un onglet, après confirmation s’il a des modifications non enregistrées.</summary>
    public void Close(DocumentViewModel document)
    {
        var index = Documents.IndexOf(document);
        if (index < 0)
            return;

        document.Diagram.FinishTitleEdit(commit: true);
        if (document.IsDirty &&
            !_dialogs.Confirm($"Fermer « {document.Title} » sans enregistrer les modifications ?", Caption))
            return;

        RememberAnalysisState(document, moveToTop: true);
        if (Documents.Count == 1)
            AddDocument();
        if (ReferenceEquals(document, ActiveDocument))
            ActiveDocument = Documents[index + 1 < Documents.Count ? index + 1 : index - 1];

        Documents.Remove(document);
        document.Diagram.Release();
        Status.Message = $"Fermé : {document.Title}";
        RememberDocuments();
    }

    private void ActivateRelative(int offset)
    {
        if (Documents.Count < 2)
            return;
        var index = Documents.IndexOf(ActiveDocument);
        ActiveDocument = Documents[(index + offset + Documents.Count) % Documents.Count];
    }

    private DocumentViewModel? FindDocument(string path) =>
        Documents.FirstOrDefault(document => document.FilePath is { } file && SamePath(file, path));

    private static bool SamePath(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            return false;
        try
        {
            return string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }
    }

    public void SetTabPlacement(DocumentTabPlacement placement)
    {
        if (!Enum.IsDefined(placement) || placement == _settings.TabPlacement)
            return;

        var updated = _settings with { TabPlacement = placement };
        try
        {
            _settingsStore.Save(updated);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"Impossible d’enregistrer les paramètres : {exception.Message}", "Paramètres");
            return;
        }

        _settings = updated;
        OnPropertyChanged(nameof(TabPlacement));
        Status.Message = $"Onglets placés : {Labels.TabPlacements.First(option => option.Value == placement).Label.ToLowerInvariant()}";
    }

    // ----- Fichiers -----

    /// <summary>Nouvel onglet, qui affiche la page d’accueil.</summary>
    public void New()
    {
        Diagram.FinishTitleEdit(commit: true);
        var document = AddDocument(Documents.IndexOf(ActiveDocument) + 1);
        ActiveDocument = document;
        Status.Message = "Nouvel onglet";
    }

    /// <summary>
    /// Ouvre un diagramme dans un nouvel onglet ; s’il est déjà ouvert, son onglet est affiché.
    /// Un onglet neuf resté vide est remplacé.
    /// </summary>
    public void Open()
    {
        Diagram.FinishTitleEdit(commit: true);
        var path = _dialogs.ShowOpenFile(OpenFileFilter);
        if (path is not null)
            OpenFile(path);
    }

    /// <summary>Ouvre un fichier de diagramme, ou affiche son onglet s’il est déjà ouvert.</summary>
    private void OpenFile(string path)
    {
        if (FindDocument(path) is { } existing)
        {
            ActiveDocument = existing;
            Status.Message = $"Déjà ouvert : {Path.GetFileName(path)}";
            RememberRecent(RecentItem.ForDiagram(existing.FilePath!));
            return;
        }

        if (OpenInNewTab(path) is not null)
        {
            RememberDocuments();
            RememberRecent(RecentItem.ForDiagram(Path.GetFullPath(path)));
        }
    }

    private DocumentViewModel? OpenInNewTab(string path)
    {
        DiagramDocument content;
        try
        {
            content = _files.Load(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _dialogs.ShowError($"Impossible d’ouvrir ce diagramme : {exception.Message}", Caption);
            return null;
        }

        var replaced = ActiveDocument.IsPristine ? ActiveDocument : null;
        var document = AddDocument(Documents.IndexOf(ActiveDocument) + 1);
        document.Diagram.ShowDocument(content);
        document.ShowsStartPage = false;
        document.FilePath = path;
        ActiveDocument = document;
        if (replaced is not null)
        {
            Documents.Remove(replaced);
            replaced.Diagram.Release();
        }

        Status.Message = $"Ouvert : {Path.GetFileName(path)}";
        return document;
    }

    public void Save() => Save(ActiveDocument);

    /// <summary>
    /// Enregistre un document dans son fichier, ou dans un fichier à choisir s’il n’a jamais été enregistré.
    /// </summary>
    /// <returns>Vrai si le document a été enregistré ; faux si l’utilisateur a renoncé ou si l’écriture a échoué.</returns>
    private bool Save(DocumentViewModel document)
    {
        if (document.ShowsStartPage)
            return false;

        var diagram = document.Diagram;
        diagram.FinishTitleEdit(commit: true);
        var path = document.FilePath ?? _dialogs.ShowSaveFile(DiagramFileFilter, ".json", document.Title);
        if (path is null)
            return false;

        var editor = diagram.Editor;
        var previousTitle = editor.PrepareTitleForSave(Path.GetFileNameWithoutExtension(path));
        try
        {
            _files.Save(path, editor.Document);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            editor.RestoreTitle(previousTitle);
            _dialogs.ShowError($"Impossible d’enregistrer le diagramme : {exception.Message}", Caption);
            return false;
        }

        // Une analyse enregistrée devient un diagramme ordinaire : son dernier état reste proposé par l’accueil.
        RememberAnalysisState(document, moveToTop: false);
        document.Analysis = null;
        document.ImportedFrom = null;
        document.FilePath = path;
        if (ReferenceEquals(document, ActiveDocument))
        {
            OnPropertyChanged(nameof(CurrentFile));
            OnPropertyChanged(nameof(DocumentTitle));
        }
        diagram.TextInput.Stop();
        editor.EndTextInputCoalescing();
        editor.MarkSaved();
        RememberDocuments();
        RememberRecent(RecentItem.ForDiagram(Path.GetFullPath(path)));
        Status.Message = $"Enregistré : {Path.GetFileName(path)}";
        return true;
    }

    /// <summary>
    /// Fermeture de l’application demandée. Si des onglets ont des modifications non enregistrées, propose de les
    /// enregistrer (Oui), de les abandonner (Non) ou de rester dans l’application (Annuler). Un enregistrement
    /// abandonné ou en échec annule la fermeture. Les traitements en arrière-plan sont arrêtés si l’on quitte.
    /// </summary>
    /// <returns>Vrai si l’application peut se fermer.</returns>
    public bool ConfirmShutdown()
    {
        foreach (var document in Documents)
            document.Diagram.FinishTitleEdit(commit: true);

        var modified = Documents.Where(document => document.IsDirty).ToArray();
        if (modified.Length > 0)
        {
            var message = modified.Length == 1
                ? $"Enregistrer les modifications de « {modified[0].Title} » avant de quitter ?"
                : "Enregistrer les modifications de ces diagrammes avant de quitter ?\n\n" +
                  string.Join("\n", modified.Select(document => $"• {document.Title}"));
            switch (_dialogs.AskYesNoCancel(message, Caption))
            {
                case null:
                    return false;
                case true:
                    foreach (var document in modified)
                    {
                        // L’onglet est affiché : l’utilisateur voit quel diagramme il enregistre.
                        ActiveDocument = document;
                        if (!Save(document))
                            return false;
                    }
                    break;
            }
        }

        foreach (var document in Documents)
            document.Diagram.CancelBackgroundWork();
        return true;
    }

    private void Export(IDiagramExporter exporter)
    {
        Diagram.FinishTitleEdit(commit: true);
        var path = _dialogs.ShowSaveFile(exporter.FileFilter, exporter.DefaultExtension, Diagram.Editor.Document.Title);
        if (path is null)
            return;

        try
        {
            _files.Export(path, Diagram.Editor.Document, exporter);
            Status.Message = $"Export {exporter.FormatName} : {Path.GetFileName(path)}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _dialogs.ShowError($"Impossible d’exporter le fichier {exporter.FormatName} : {exception.Message}", Caption);
        }
    }

    private void ExportImage(IDiagramImageExporter exporter)
    {
        var diagram = Diagram;
        diagram.FinishTitleEdit(commit: true);
        var suggestedName = CurrentFile is null ? diagram.Editor.Document.Title : Path.GetFileNameWithoutExtension(CurrentFile);
        var path = _dialogs.ShowSaveFile(exporter.FileFilter, exporter.DefaultExtension, suggestedName);
        if (path is null)
            return;

        try
        {
            exporter.Export(diagram, path);
            Status.Message = $"Export {exporter.FormatName} : {Path.GetFileName(path)}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                              ArgumentException or InvalidOperationException or NotSupportedException)
        {
            _dialogs.ShowError($"Impossible d’exporter le diagramme en {exporter.FormatName} : {exception.Message}", Caption);
        }
    }

    /// <summary>Mémorise les onglets ouverts (dans leur ordre) et l’onglet actif.</summary>
    private void RememberDocuments()
    {
        var updated = WithOpenTabs();
        if (updated.Equals(_settings))
            return;

        _settings = updated;
        try
        {
            _settingsStore.Save(_settings);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowWarning(
                $"Le diagramme a été chargé ou enregistré, mais son chemin n’a pas pu être mémorisé : {exception.Message}",
                Caption);
        }
    }

    /// <summary>Paramètres avec les onglets à rouvrir : diagrammes enregistrés et analyses, dans l’ordre des onglets.</summary>
    private UserSettings WithOpenTabs()
    {
        var tabs = new List<RecentItem>();
        int? active = null;
        foreach (var document in Documents)
        {
            if (ToOpenTab(document) is not { } tab)
                continue;
            if (ReferenceEquals(document, ActiveDocument))
                active = tabs.Count;
            tabs.Add(tab);
        }

        return _settings with
        {
            OpenTabs = tabs,
            ActiveTabIndex = active,
            LastDocumentPath = ActiveDocument.FilePath ?? _settings.LastDocumentPath
        };
    }

    private static RecentItem? ToOpenTab(DocumentViewModel document) =>
        document.FilePath is { } path ? RecentItem.ForDiagram(path)
        : document.Analysis is { } origin && !document.ShowsStartPage ? ToRecent(origin)
        : null;

    /// <summary>Fermeture de l’application : mémorise l’état des analyses et les onglets, pour les rouvrir au démarrage.</summary>
    public void Shutdown()
    {
        foreach (var document in Documents)
            RememberAnalysisState(document, moveToTop: false, quiet: true);
        try
        {
            RememberDocumentsSilently();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // L’application se ferme : l’échec n’empêche pas la fermeture.
        }
    }

    private void RememberDocumentsSilently()
    {
        var updated = WithOpenTabs();
        if (updated.Equals(_settings))
            return;
        _settings = updated;
        _settingsStore.Save(_settings);
    }

    // ----- Affichage et paramètres -----

    public void ToggleDarkMode()
    {
        Appearance.IsDarkMode = !Appearance.IsDarkMode;
        _theme.Apply(Appearance.IsDarkMode ? AppTheme.Dark : AppTheme.Light);
        Status.Message = Appearance.IsDarkMode ? "Mode sombre activé" : "Mode clair activé";
    }

    public void OpenSettings()
    {
        var settings = new SettingsViewModel(_settings, _fonts);
        if (!_dialogs.ShowSettings(settings) || settings.Result is not { } updated)
            return;

        try
        {
            _settingsStore.Save(updated);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"Impossible d’enregistrer les paramètres : {exception.Message}", "Paramètres");
            return;
        }

        _settings = updated;
        ApplySettings(updated);
        OnPropertyChanged(nameof(TabPlacement));
        Status.Message = "Paramètres enregistrés";
    }

    /// <summary>Applique thème, polices et grille ; les textes sont remesurés si la police du diagramme change.</summary>
    private void ApplySettings(UserSettings settings)
    {
        var diagramFontChanged = Appearance.DiagramFontFamily != settings.DiagramFontFamily;
        Appearance.ApplicationFontFamily = settings.ApplicationFontFamily;
        Appearance.DiagramFontFamily = settings.DiagramFontFamily;
        Appearance.ShowCanvasGrid = settings.ShowCanvasGrid;
        Appearance.IsDarkMode = settings.DefaultTheme == AppTheme.Dark;
        _theme.Apply(settings.DefaultTheme);
        if (!diagramFontChanged)
            return;
        foreach (var document in Documents)
            document.Diagram.Editor.RemeasureTextNodes();
    }
}
