using System.Collections.Concurrent;
using System.Windows.Media;

namespace ArchiViewer.UI.Controls.Rendering;

/// <summary>Tracé d’icône (syntaxe des chemins SVG, boîte de 24 × 24) converti en géométrie WPF figée, mise en cache.</summary>
public static class IconGeometry
{
    private static readonly ConcurrentDictionary<string, Geometry> Cache = new(StringComparer.Ordinal);

    /// <exception cref="FormatException">Le tracé n’est pas valide.</exception>
    public static Geometry Parse(string data) => Cache.GetOrAdd(data, static text =>
    {
        var geometry = Geometry.Parse(text);
        geometry.Freeze();
        return geometry;
    });
}
