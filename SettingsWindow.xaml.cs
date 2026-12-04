using ArchiViewer.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ArchiViewer;

public partial class SettingsWindow : Window
{
    private readonly FontFamily[] _fontFamilies;
    private readonly string? _lastDocumentPath;

    internal UserSettings UpdatedSettings { get; private set; } = new();

    internal SettingsWindow(UserSettings settings)
    {
        InitializeComponent();
        _lastDocumentPath = settings.LastDocumentPath;
        _fontFamilies = Fonts.SystemFontFamilies
            .OrderBy(font => font.Source, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
        ApplicationFontInput.ItemsSource = _fontFamilies;
        DiagramFontInput.ItemsSource = _fontFamilies;
        DefaultThemeInput.SelectedValue = settings.DefaultTheme;
        ShowCanvasGridInput.IsChecked = settings.ShowCanvasGrid;
        ApplicationFontInput.SelectedItem = FindFont(settings.ApplicationFontFamily);
        DiagramFontInput.SelectedItem = FindFont(settings.DiagramFontFamily);
        FontFamily = new FontFamily(settings.ApplicationFontFamily);
        UpdateFontPreviews();
    }

    private FontFamily FindFont(string source) =>
        _fontFamilies.FirstOrDefault(font =>
            string.Equals(font.Source, source, StringComparison.OrdinalIgnoreCase))
        ?? _fontFamilies.First(font =>
            string.Equals(font.Source, "Segoe UI", StringComparison.OrdinalIgnoreCase));

    private void ApplicationFontInput_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        UpdateFontPreviews();

    private void DiagramFontInput_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        UpdateFontPreviews();

    private void UpdateFontPreviews()
    {
        if (ApplicationFontInput.SelectedItem is FontFamily applicationFont)
            ApplicationFontPreview.FontFamily = applicationFont;
        if (DiagramFontInput.SelectedItem is FontFamily diagramFont)
            DiagramFontPreview.FontFamily = diagramFont;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DefaultThemeInput.SelectedValue is not string defaultTheme ||
            ApplicationFontInput.SelectedItem is not FontFamily applicationFont ||
            DiagramFontInput.SelectedItem is not FontFamily diagramFont)
        {
            MessageBox.Show(this, "Sélectionnez un thème et les deux polices avant d’enregistrer.",
                "Paramètres", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        UpdatedSettings = new UserSettings
        {
            DefaultTheme = defaultTheme,
            ApplicationFontFamily = applicationFont.Source,
            DiagramFontFamily = diagramFont.Source,
            ShowCanvasGrid = ShowCanvasGridInput.IsChecked == true,
            LastDocumentPath = _lastDocumentPath
        };
        DialogResult = true;
    }
}
