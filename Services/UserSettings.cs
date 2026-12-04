namespace ArchiViewer.Services;

internal sealed class UserSettings
{
    public string DefaultTheme { get; set; } = "Light";
    public string ApplicationFontFamily { get; set; } = "Segoe UI";
    public string DiagramFontFamily { get; set; } = "Segoe UI";
    public bool ShowCanvasGrid { get; set; } = true;
    public string? LastDocumentPath { get; set; }
}
