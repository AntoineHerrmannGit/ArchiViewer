using System.Collections.ObjectModel;
using ArchiViewer.Analysis;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.CodeAnalysis;

/// <summary>Analyse demandée par le dialogue.</summary>
public sealed record AnalysisRequest(ICodeAnalyzer Analyzer, string SourcePath, IReadOnlyDictionary<string, string> Options, bool Optimize);

/// <summary>
/// Dialogue « Analyser du code » : langage, source (fichier ou dossier), options du langage et options communes.
/// Le langage suit la source choisie ; les dernières valeurs sont reprises des paramètres. Les options sont
/// décrites par le langage : ce ViewModel ne connaît aucun langage en particulier.
/// </summary>
public sealed class AnalysisDialogViewModel : ObservableObject
{
    public const string MissingSourceMessage = "Choisissez la source à analyser.";

    private readonly ICodeAnalyzerCatalog _catalog;
    private readonly UserSettings _settings;
    private readonly IDialogService _dialogs;
    private ICodeAnalyzer _analyzer;
    private string _sourcePath = string.Empty;
    private bool _optimize;

    public AnalysisDialogViewModel(ICodeAnalyzerCatalog catalog, UserSettings settings, IDialogService dialogs)
    {
        if (catalog.Analyzers.Count == 0)
            throw new InvalidOperationException("Aucun langage d’analyse n’est enregistré.");

        _catalog = catalog;
        _settings = settings;
        _dialogs = dialogs;
        _optimize = settings.OptimizeAfterAnalysis;
        _analyzer = catalog.Find(settings.LastAnalyzerId) ?? catalog.Analyzers[0];
        _sourcePath = LastSource(_analyzer) ?? string.Empty;
        LoadOptions();
        BrowseCommand = new RelayCommand(Browse);
    }

    public IReadOnlyList<ICodeAnalyzer> Analyzers => _catalog.Analyzers;

    /// <summary>Vrai s’il y a plusieurs langages : la liste n’est utile qu’alors.</summary>
    public bool HasSeveralAnalyzers => Analyzers.Count > 1;

    public ICodeAnalyzer Analyzer
    {
        get => _analyzer;
        set
        {
            if (value is null || ReferenceEquals(value, _analyzer))
                return;
            _analyzer = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SourceHint));
            OnPropertyChanged(nameof(OptionsTitle));
            LoadOptions();
        }
    }

    /// <summary>Chemin de la source ; choisir une source d’un autre langage change le langage.</summary>
    public string SourcePath
    {
        get => _sourcePath;
        set
        {
            if (!SetProperty(ref _sourcePath, value ?? string.Empty))
                return;
            if (_catalog.FindForSource(_sourcePath) is { } analyzer && !Analyzer.Accepts(_sourcePath))
                Analyzer = analyzer;
        }
    }

    /// <summary>« Solution .NET (*.sln;*.slnx) » ou « Dossier ».</summary>
    public string SourceHint => Analyzer.SourceKind == AnalysisSourceKind.Folder
        ? $"{Analyzer.SourceDescription} (dossier)"
        : Analyzer.FileFilter().Split('|')[0];

    public string OptionsTitle => $"Options {Analyzer.Name}";

    public ObservableCollection<AnalysisOptionViewModel> Options { get; } = [];

    public bool OptimizeAfterAnalysis
    {
        get => _optimize;
        set => SetProperty(ref _optimize, value);
    }

    public RelayCommand BrowseCommand { get; }

    /// <summary>Demande validée, renseignée par <see cref="TryAccept"/>.</summary>
    public AnalysisRequest? Result { get; private set; }

    /// <summary>Paramètres à mémoriser : langage, options de ce langage, optimisation (renseignés avec <see cref="Result"/>).</summary>
    public UserSettings? UpdatedSettings { get; private set; }

    /// <summary>Valide la saisie ; renvoie le message d’erreur, ou null si l’analyse peut commencer.</summary>
    public string? TryAccept()
    {
        var path = SourcePath.Trim().Trim('"');
        if (path.Length == 0)
            return MissingSourceMessage;

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return $"Le chemin « {path} » n’est pas valide.";
        }

        if (Analyzer.SourceKind == AnalysisSourceKind.Folder)
        {
            if (!Directory.Exists(fullPath))
                return $"Le dossier « {fullPath} » est introuvable.";
        }
        else
        {
            if (!Analyzer.Accepts(fullPath))
                return $"« {Path.GetFileName(fullPath)} » n’est pas pris en charge par l’analyse {Analyzer.Name} " +
                       $"({string.Join(", ", Analyzer.FilePatterns.Select(pattern => pattern.StartsWith('.') ? "*" + pattern : pattern))}).";
            if (!File.Exists(fullPath))
                return $"Le fichier « {fullPath} » est introuvable.";
        }

        var options = Options.ToDictionary(option => option.Option.Key, option => option.Value);
        Result = new AnalysisRequest(Analyzer, fullPath, options, OptimizeAfterAnalysis);
        var analysisOptions = new Dictionary<string, IReadOnlyDictionary<string, string>>(_settings.AnalysisOptions)
        {
            [Analyzer.Id] = options
        };
        UpdatedSettings = _settings with
        {
            LastAnalyzerId = Analyzer.Id,
            OptimizeAfterAnalysis = OptimizeAfterAnalysis,
            AnalysisOptions = analysisOptions
        };
        return null;
    }

    private void Browse()
    {
        var path = Analyzer.SourceKind == AnalysisSourceKind.Folder
            ? _dialogs.ShowOpenFolder("Choisir le dossier à analyser")
            : _dialogs.ShowOpenFile(Analyzer.FileFilter(), "Choisir la source à analyser");
        if (path is not null)
            SourcePath = path;
    }

    private void LoadOptions()
    {
        var saved = _settings.AnalysisOptions.TryGetValue(Analyzer.Id, out var values) ? values : null;
        var current = new AnalysisOptionValues(saved);
        Options.Clear();
        foreach (var option in Analyzer.Options)
            Options.Add(AnalysisOptionViewModel.Create(option, current));
    }

    /// <summary>Dernière source analysée avec ce langage, d’après les fichiers récents.</summary>
    private string? LastSource(ICodeAnalyzer analyzer) =>
        _settings.RecentItems.FirstOrDefault(item => item.Kind == RecentItemKind.Analysis && item.AnalyzerId == analyzer.Id)?.Path;
}
