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

    /// <summary>Documents ouverts dans les onglets, dans l’ordre, rouverts au démarrage.</summary>
    public IReadOnlyList<string> OpenDocumentPaths { get; init; } = [];

    /// <summary>Égalité par valeur, y compris le contenu de la liste des documents ouverts.</summary>
    public bool Equals(UserSettings? other) =>
        other is not null &&
        DefaultTheme == other.DefaultTheme &&
        ApplicationFontFamily == other.ApplicationFontFamily &&
        DiagramFontFamily == other.DiagramFontFamily &&
        ShowCanvasGrid == other.ShowCanvasGrid &&
        LastDocumentPath == other.LastDocumentPath &&
        TabPlacement == other.TabPlacement &&
        (OpenDocumentPaths ?? []).SequenceEqual(other.OpenDocumentPaths ?? []);

    public override int GetHashCode() =>
        HashCode.Combine(DefaultTheme, ApplicationFontFamily, DiagramFontFamily, ShowCanvasGrid, LastDocumentPath, TabPlacement, OpenDocumentPaths?.Count ?? 0);
}
