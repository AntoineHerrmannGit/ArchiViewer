using System.Windows.Media;
using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.App.Services;

/// <summary>Polices installées, triées sans tenir compte de la casse.</summary>
public sealed class WpfFontCatalog : IFontCatalog
{
    private IReadOnlyList<string>? _fonts;

    public IReadOnlyList<string> FontFamilies => _fonts ??= Fonts.SystemFontFamilies
        .Select(font => font.Source)
        .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
        .ToArray();
}
