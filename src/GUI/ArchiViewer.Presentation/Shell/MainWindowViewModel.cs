using System.Collections.ObjectModel;
using ArchiViewer.Analysis;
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
