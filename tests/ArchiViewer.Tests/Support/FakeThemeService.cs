using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Settings;

namespace ArchiViewer.Tests.Support;

/// <summary>Service de thème factice qui mémorise le thème appliqué.</summary>
public sealed class FakeThemeService : IThemeService
{
    public List<AppTheme> Applied { get; } = [];

    public void Apply(AppTheme theme) => Applied.Add(theme);
}
