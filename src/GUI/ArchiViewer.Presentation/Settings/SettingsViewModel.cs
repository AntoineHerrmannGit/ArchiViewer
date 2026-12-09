using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Settings;

/// <summary>Fenêtre des paramètres : thème par défaut, grille, polices, position des onglets.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    public const string MissingChoiceMessage = "Sélectionnez un thème et les deux polices avant d’enregistrer.";

    private readonly UserSettings _initial;
    private Option<AppTheme>? _theme;
    private bool _showCanvasGrid;
    private string? _applicationFont;
    private string? _diagramFont;
    private Option<DocumentTabPlacement>? _tabPlacement;

    public SettingsViewModel(UserSettings settings, IFontCatalog fonts)
    {
        _initial = settings;
        Fonts = fonts.FontFamilies;
        _theme = ThemeOptions.FirstOrDefault(option => option.Value == settings.DefaultTheme);
        _showCanvasGrid = settings.ShowCanvasGrid;
        _applicationFont = FindFont(settings.ApplicationFontFamily);
        _diagramFont = FindFont(settings.DiagramFontFamily);
        _tabPlacement = TabPlacementOptions.FirstOrDefault(option => option.Value == settings.TabPlacement);
    }

    public static IReadOnlyList<Option<AppTheme>> ThemeOptions { get; } =
    [
        new(AppTheme.Light, "Clair"),
        new(AppTheme.Dark, "Sombre")
    ];

    public IReadOnlyList<string> Fonts { get; }

    public Option<AppTheme>? Theme
    {
        get => _theme;
        set => SetProperty(ref _theme, value);
    }

    public bool ShowCanvasGrid
    {
        get => _showCanvasGrid;
        set => SetProperty(ref _showCanvasGrid, value);
    }

    public string? ApplicationFont
    {
        get => _applicationFont;
        set => SetProperty(ref _applicationFont, value);
    }

    public string? DiagramFont
    {
        get => _diagramFont;
        set => SetProperty(ref _diagramFont, value);
    }

    public static IReadOnlyList<Option<DocumentTabPlacement>> TabPlacementOptions => Labels.TabPlacements;

    /// <summary>Position de la barre d’onglets.</summary>
    public Option<DocumentTabPlacement>? TabPlacement
    {
        get => _tabPlacement;
        set => SetProperty(ref _tabPlacement, value);
    }

    /// <summary>Paramètres validés, renseignés par <see cref="TryAccept"/>.</summary>
    public UserSettings? Result { get; private set; }

    /// <summary>Valide les choix ; renvoie le message d’erreur, ou null si les paramètres sont prêts.</summary>
    public string? TryAccept()
    {
        if (Theme is null || ApplicationFont is null || DiagramFont is null)
            return MissingChoiceMessage;

        Result = _initial with
        {
            DefaultTheme = Theme.Value,
            ApplicationFontFamily = ApplicationFont,
            DiagramFontFamily = DiagramFont,
            ShowCanvasGrid = ShowCanvasGrid,
            TabPlacement = TabPlacement?.Value ?? _initial.TabPlacement
        };
        return null;
    }

    /// <summary>Police installée portant ce nom (sans tenir compte de la casse), sinon Segoe UI, sinon rien.</summary>
    private string? FindFont(string name) =>
        Fonts.FirstOrDefault(font => string.Equals(font, name, StringComparison.OrdinalIgnoreCase))
        ?? Fonts.FirstOrDefault(font => string.Equals(font, UserSettings.DefaultFontFamily, StringComparison.OrdinalIgnoreCase));
}
