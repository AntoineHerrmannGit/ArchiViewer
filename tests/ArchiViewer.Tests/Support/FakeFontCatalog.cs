using ArchiViewer.Presentation.Infrastructure;

namespace ArchiViewer.Tests.Support;

/// <summary>Catalogue de polices fixe.</summary>
public sealed class FakeFontCatalog : IFontCatalog
{
    public IReadOnlyList<string> FontFamilies { get; } = ["Arial", "Consolas", "Segoe UI"];
}
