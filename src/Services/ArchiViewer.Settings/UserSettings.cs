namespace ArchiViewer.Settings;

/// <summary>Paramètres utilisateur. L’ordre des propriétés fixe l’ordre du JSON.</summary>
public sealed record UserSettings
{
    public const string DefaultFontFamily = "Segoe UI";

    public AppTheme DefaultTheme { get; init; } = AppTheme.Light;
    public string ApplicationFontFamily { get; init; } = DefaultFontFamily;
    public string DiagramFontFamily { get; init; } = DefaultFontFamily;
    public bool ShowCanvasGrid { get; init; } = true;
    public string? LastDocumentPath { get; init; }
}
