using ArchiViewer.Settings;

namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Application du thème aux ressources de l’interface.</summary>
public interface IThemeService
{
    void Apply(AppTheme theme);
}
