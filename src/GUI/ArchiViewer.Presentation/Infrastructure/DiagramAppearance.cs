using ArchiViewer.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Apparence courante : thème, polices, grille. Partagée par les vues et la mesure du texte.</summary>
public sealed class DiagramAppearance : ObservableObject
{
    private bool _isDarkMode;
    private string _applicationFontFamily = UserSettings.DefaultFontFamily;
    private string _diagramFontFamily = UserSettings.DefaultFontFamily;
    private bool _showCanvasGrid = true;

    public bool IsDarkMode
    {
        get => _isDarkMode;
        set => SetProperty(ref _isDarkMode, value);
    }

    public string ApplicationFontFamily
    {
        get => _applicationFontFamily;
        set => SetProperty(ref _applicationFontFamily, value);
    }

    public string DiagramFontFamily
    {
        get => _diagramFontFamily;
        set => SetProperty(ref _diagramFontFamily, value);
    }

    public bool ShowCanvasGrid
    {
        get => _showCanvasGrid;
        set => SetProperty(ref _showCanvasGrid, value);
    }

    /// <summary>Couleur du texte principal du thème (sert au contraste des titres posés sur une image).</summary>
    public string PrimaryTextHex => IsDarkMode ? "#E8EDF5" : "#303B35";
}
