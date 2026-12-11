namespace ArchiViewer.Settings;

/// <summary>Paramètres utilisateur. L’ordre des propriétés fixe l’ordre du JSON.</summary>
public sealed record UserSettings
{
    public const string DefaultFontFamily = "Segoe UI";

    public AppTheme DefaultTheme { get; init; } = AppTheme.Light;
    public string ApplicationFontFamily { get; init; } = DefaultFontFamily;
    public string DiagramFontFamily { get; init; } = DefaultFontFamily;
    public bool ShowCanvasGrid { get; init; } = true;

    /// <summary>Document actif à la fermeture (ou dernier ouvert ou enregistré).</summary>
    public string? LastDocumentPath { get; init; }

    /// <summary>Position de la barre d’onglets.</summary>
    public DocumentTabPlacement TabPlacement { get; init; } = DocumentTabPlacement.Top;

    /// <summary>
    /// Onglets ouverts, dans l’ordre, rouverts au démarrage : diagrammes (leur fichier) et analyses (leur état
    /// mémorisé). Les onglets vierges ou sur la page d’accueil n’y figurent pas.
    /// </summary>
    public IReadOnlyList<RecentItem> OpenTabs { get; init; } = [];

    /// <summary>Position de l’onglet actif dans <see cref="OpenTabs"/>, ou null.</summary>
    public int? ActiveTabIndex { get; init; }

    /// <summary>Fichiers récents de la page d’accueil, le plus récent en premier (au plus 10).</summary>
    public IReadOnlyList<RecentItem> RecentItems { get; init; } = [];

    /// <summary>Dernier langage choisi dans le dialogue d’analyse.</summary>
    public string? LastAnalyzerId { get; init; }

    /// <summary>Optimiser la disposition après une analyse.</summary>
    public bool OptimizeAfterAnalysis { get; init; } = true;

    /// <summary>Dernières options d’analyse, par langage.</summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> AnalysisOptions { get; init; } =
        new Dictionary<string, IReadOnlyDictionary<string, string>>();

    /// <summary>Égalité par valeur, y compris le contenu des listes et des options.</summary>
    public bool Equals(UserSettings? other) =>
        other is not null &&
        DefaultTheme == other.DefaultTheme &&
        ApplicationFontFamily == other.ApplicationFontFamily &&
        DiagramFontFamily == other.DiagramFontFamily &&
        ShowCanvasGrid == other.ShowCanvasGrid &&
        LastDocumentPath == other.LastDocumentPath &&
        TabPlacement == other.TabPlacement &&
        (OpenTabs ?? []).SequenceEqual(other.OpenTabs ?? []) &&
        ActiveTabIndex == other.ActiveTabIndex &&
        (RecentItems ?? []).SequenceEqual(other.RecentItems ?? []) &&
        LastAnalyzerId == other.LastAnalyzerId &&
        OptimizeAfterAnalysis == other.OptimizeAfterAnalysis &&
        SettingsEquality.Equal(AnalysisOptions, other.AnalysisOptions);

    public override int GetHashCode() =>
        HashCode.Combine(DefaultTheme, ApplicationFontFamily, DiagramFontFamily, ShowCanvasGrid, LastDocumentPath, TabPlacement, OpenTabs?.Count ?? 0);
}
