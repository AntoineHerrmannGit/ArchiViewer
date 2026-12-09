using System.Windows;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Settings;
using ArchiViewer.UI.Controls.Themes;

namespace ArchiViewer.App.Services;

/// <summary>Applique le thème aux ressources de l’application.</summary>
public sealed class WpfThemeService(DiagramAppearance appearance) : IThemeService
{
    public void Apply(AppTheme theme) =>
        ThemeResources.Apply(Application.Current.Resources, theme == AppTheme.Dark, appearance.ShowCanvasGrid);
}
