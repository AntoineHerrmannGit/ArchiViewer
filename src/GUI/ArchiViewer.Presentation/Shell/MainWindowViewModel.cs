using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Files;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Properties;
using ArchiViewer.Presentation.Settings;
using ArchiViewer.Presentation.Toolbox;
using ArchiViewer.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Shell;

/// <summary>Élément du menu « Exporter ».</summary>
public sealed record ExportMenuItem(string Header, RelayCommand Command);

/// <summary>Fenêtre principale : fichiers, historique, affichage, paramètres et barre d’état.</summary>
public sealed class MainWindowViewModel : ObservableObject
{
    public const string DiagramFileFilter = "Diagramme ArchiViewer (*.json)|*.json";
    public const string OpenFileFilter = "Diagramme ArchiViewer (*.json)|*.json|Tous les fichiers|*.*";
    public const string UntitledDocumentTitle = "Diagramme sans titre";
    private const string Caption = "ArchiViewer";

    private readonly IDiagramFileService _files;
    private readonly IUserSettingsStore _settingsStore;
    private readonly IDialogService _dialogs;
    private readonly IThemeService _theme;
    private readonly IFontCatalog _fonts;
    private UserSettings _settings = new();
    private string? _currentFile;
    private bool _isTipsOpen;

    public MainWindowViewModel(
        DiagramViewModel diagram,
        PropertiesViewModel properties,
        ToolboxViewModel toolbox,
        IDiagramFileService files,
        IDiagramExporterCatalog exporters,
        IEnumerable<IDiagramImageExporter> imageExporters,
        IUserSettingsStore settingsStore,
        IDialogService dialogs,
        IThemeService theme,
        IFontCatalog fonts)
    {
        Diagram = diagram;
        Properties = properties;
        Toolbox = toolbox;
        _files = files;
        _settingsStore = settingsStore;
        _dialogs = dialogs;
        _theme = theme;
        _fonts = fonts;

        NewCommand = new RelayCommand(New);
        OpenCommand = new RelayCommand(Open);
        SaveCommand = new RelayCommand(Save);
        UndoCommand = new RelayCommand(diagram.Undo, () => diagram.Editor.CanUndo);
        RedoCommand = new RelayCommand(diagram.Redo, () => diagram.Editor.CanRedo);
        ToggleDarkModeCommand = new RelayCommand(ToggleDarkMode);
        OpenSettingsCommand = new RelayCommand(OpenSettings);
        ShowTipsCommand = new RelayCommand(() => IsTipsOpen = true);
        CloseTipsCommand = new RelayCommand(() => IsTipsOpen = false);

        ExportItems =
        [
            .. exporters.Exporters.Select(exporter => new ExportMenuItem(
                $"Exporter en _{exporter.FormatName}…", new RelayCommand(() => Export(exporter)))),
            .. imageExporters.Select(exporter => new ExportMenuItem(
                $"Exporter en _{exporter.FormatName}…", new RelayCommand(() => ExportImage(exporter))))
        ];

        diagram.Editor.HistoryChanged += (_, _) =>
        {
            UndoCommand.NotifyCanExecuteChanged();
            RedoCommand.NotifyCanExecuteChanged();
        };
    }

    public DiagramViewModel Diagram { get; }
    public PropertiesViewModel Properties { get; }
    public ToolboxViewModel Toolbox { get; }
    public StatusBarViewModel Status => Diagram.Status;
    public DiagramAppearance Appearance => Diagram.Appearance;

    public RelayCommand NewCommand { get; }
    public RelayCommand OpenCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand UndoCommand { get; }
    public RelayCommand RedoCommand { get; }
    public RelayCommand ToggleDarkModeCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }
    public RelayCommand ShowTipsCommand { get; }
    public RelayCommand CloseTipsCommand { get; }

    /// <summary>Formats d’export : texte (catalogue) puis images.</summary>
    public IReadOnlyList<ExportMenuItem> ExportItems { get; }

    /// <summary>Fichier du document, ou null s’il n’a jamais été enregistré.</summary>
    public string? CurrentFile
    {
        get => _currentFile;
        private set
        {
            if (SetProperty(ref _currentFile, value))
                OnPropertyChanged(nameof(DocumentTitle));
        }
    }

    /// <summary>Nom affiché dans la barre d’état.</summary>
    public string DocumentTitle => CurrentFile is null ? UntitledDocumentTitle : Path.GetFileNameWithoutExtension(CurrentFile);

    public bool IsTipsOpen
    {
        get => _isTipsOpen;
        set => SetProperty(ref _isTipsOpen, value);
    }

    public UserSettings Settings => _settings;

    /// <summary>Démarrage : lit et applique les paramètres, puis rouvre le dernier document.</summary>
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
        if (!string.IsNullOrWhiteSpace(_settings.LastDocumentPath))
            LoadFromFile(_settings.LastDocumentPath);
    }

    // ----- Fichiers -----

    public void New()
    {
        Diagram.FinishTitleEdit(commit: true);
        if (!ConfirmDiscard())
            return;

        Diagram.ShowDocument(null);
        CurrentFile = null;
        Status.Message = "Nouveau diagramme";
    }

    public void Open()
    {
        Diagram.FinishTitleEdit(commit: true);
        var path = _dialogs.ShowOpenFile(OpenFileFilter);
        if (path is null || !ConfirmDiscard())
            return;

        LoadFromFile(path);
    }

    public void Save()
    {
        Diagram.FinishTitleEdit(commit: true);
        var path = CurrentFile ?? _dialogs.ShowSaveFile(DiagramFileFilter, ".json");
        if (path is null)
            return;

        var editor = Diagram.Editor;
        var previousTitle = editor.PrepareTitleForSave(Path.GetFileNameWithoutExtension(path));
        try
        {
            _files.Save(path, editor.Document);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            editor.RestoreTitle(previousTitle);
            _dialogs.ShowError($"Impossible d’enregistrer le diagramme : {exception.Message}", Caption);
            return;
        }

        CurrentFile = path;
        RememberLastDocument(path);
        Diagram.TextInput.Stop();
        editor.EndTextInputCoalescing();
        editor.MarkSaved();
        Status.Message = $"Enregistré : {Path.GetFileName(path)}";
    }

    private void LoadFromFile(string path)
    {
        DiagramDocument document;
        try
        {
            document = _files.Load(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _dialogs.ShowError($"Impossible d’ouvrir ce diagramme : {exception.Message}", Caption);
            return;
        }

        Diagram.ShowDocument(document);
        CurrentFile = path;
        Status.Message = $"Ouvert : {Path.GetFileName(path)}";
        RememberLastDocument(path);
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
        Diagram.FinishTitleEdit(commit: true);
        var suggestedName = CurrentFile is null ? Diagram.Editor.Document.Title : Path.GetFileNameWithoutExtension(CurrentFile);
        var path = _dialogs.ShowSaveFile(exporter.FileFilter, exporter.DefaultExtension, suggestedName);
        if (path is null)
            return;

        try
        {
            exporter.Export(path);
            Status.Message = $"Export {exporter.FormatName} : {Path.GetFileName(path)}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                              ArgumentException or InvalidOperationException or NotSupportedException)
        {
            _dialogs.ShowError($"Impossible d’exporter le diagramme en {exporter.FormatName} : {exception.Message}", Caption);
        }
    }

    private bool ConfirmDiscard() =>
        !Diagram.Editor.IsDirty || _dialogs.Confirm("Abandonner les modifications non enregistrées ?", Caption);

    private void RememberLastDocument(string path)
    {
        _settings = _settings with { LastDocumentPath = path };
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
        if (diagramFontChanged)
            Diagram.Editor.RemeasureTextNodes();
    }
}
