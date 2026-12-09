namespace ArchiViewer.UI.Controls.Themes;

/// <summary>Couleurs des deux thèmes (clair, sombre), par clé de ressource.</summary>
public static class ThemePalette
{
    public const string Accent = "Accent";
    public const string WindowBrush = "ThemeWindowBrush";
    public const string SurfaceBrush = "ThemeSurfaceBrush";
    public const string CanvasSurfaceBrush = "ThemeCanvasSurfaceBrush";
    public const string PrimaryTextBrush = "ThemePrimaryTextBrush";
    public const string SecondaryTextBrush = "ThemeSecondaryTextBrush";
    public const string ControlBorderBrush = "ThemeControlBorderBrush";
    public const string EdgeLabelBrush = "ThemeEdgeLabelBrush";
    public const string MarqueeFillBrush = "ThemeMarqueeFillBrush";
    public const string GridBrush = "GridBrush";
    public const string CanvasBackgroundBrush = "ThemeCanvasBackgroundBrush";

    /// <summary>Couleurs unies : clé, clair, sombre.</summary>
    public static IReadOnlyList<(string Key, string Light, string Dark)> Colors { get; } =
    [
        (Accent, "#557665", "#635BFF"),
        (WindowBrush, "#F7F5EF", "#111824"),
        (SurfaceBrush, "#FFFEF9", "#1C2634"),
        (CanvasSurfaceBrush, "#FBF9F3", "#121B27"),
        (PrimaryTextBrush, "#303B35", "#E8EDF5"),
        (SecondaryTextBrush, "#6E7D73", "#A7B3C4"),
        ("ThemeControlBackgroundBrush", "#EFF2EC", "#2A3647"),
        ("ThemeControlForegroundBrush", "#34443A", "#E8EDF5"),
        ("ThemeInputBackgroundBrush", "#FFFEFA", "#242F3E"),
        (ControlBorderBrush, "#D9E1D8", "#3A485C"),
        ("ThemeSeparatorBrush", "#E8E9E1", "#303C4D"),
        ("ThemeSplitterBrush", "#D4DDD5", "#39475B"),
        ("ThemeStatusBrush", "#F0F1E9", "#18212D"),
        ("ThemeControlHoverBrush", "#E2EBE2", "#354256"),
        ("ThemeItemHoverBrush", "#EEF2EB", "#2A3647"),
        ("ThemeItemSelectedBrush", "#DDE9DF", "#35455B"),
        ("ThemeSidebarBrush", "#E9EFE8", "#152238"),
        ("ThemeSidebarTextBrush", "#708075", "#B4C0D2"),
        ("ThemeSidebarButtonBackgroundBrush", "#F7F8F2", "#1D2B42"),
        ("ThemeSidebarButtonForegroundBrush", "#34443A", "#E5ECF7"),
        ("ThemeSidebarButtonBorderBrush", "#D4DED4", "#32415B"),
        ("ThemeSidebarButtonHoverBrush", "#E3ECE4", "#2B3C58"),
        ("ThemeSidebarButtonHoverBorderBrush", "#C4D4C7", "#52688B"),
        ("ThemeSidebarButtonPressedBrush", "#D9E5DA", "#354A6B"),
        ("ThemeSidebarButtonActiveBrush", "#DDE9DF", "#E8E7FF"),
        ("ThemeSidebarButtonResetBrush", "#F7F8F2", "#1D2B42"),
        (EdgeLabelBrush, "#68766D", "#CBD5E1")
    ];

    /// <summary>Grille du canevas : fond et lignes, clair puis sombre.</summary>
    public static (string Background, string Line) GetGridColors(bool dark) =>
        dark ? ("#101722", "#1F2A39") : ("#FBF9F3", "#EBE9E0");

    /// <summary>Couleur du texte principal (sert au contraste du titre posé sur une image).</summary>
    public static string GetPrimaryTextHex(bool dark) => dark ? "#E8EDF5" : "#303B35";
}
