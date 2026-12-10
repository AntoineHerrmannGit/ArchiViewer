using System.Globalization;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Persistence.Interchange;

/// <summary>
/// Couleur d’un autre logiciel (« #1E88E5 », « red », « transparent ») ramenée à la couleur la plus proche de la
/// palette d’ArchiViewer.
/// </summary>
public static class ColorMatcher
{
    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["black"] = "#000000", ["white"] = "#FFFFFF", ["gray"] = "#808080", ["grey"] = "#808080",
        ["lightgray"] = "#D3D3D3", ["lightgrey"] = "#D3D3D3", ["darkgray"] = "#A9A9A9", ["red"] = "#FF0000",
        ["green"] = "#008000", ["blue"] = "#0000FF", ["yellow"] = "#FFFF00", ["orange"] = "#FFA500",
        ["purple"] = "#800080", ["pink"] = "#FFC0CB", ["brown"] = "#A52A2A", ["cyan"] = "#00FFFF",
        ["magenta"] = "#FF00FF", ["lime"] = "#00FF00", ["teal"] = "#008080", ["navy"] = "#000080",
        ["maroon"] = "#800000", ["olive"] = "#808000", ["silver"] = "#C0C0C0", ["gold"] = "#FFD700",
        ["lightblue"] = "#ADD8E6", ["lightgreen"] = "#90EE90", ["lightyellow"] = "#FFFFE0", ["darkgreen"] = "#006400",
        ["darkblue"] = "#00008B", ["darkred"] = "#8B0000", ["salmon"] = "#FA8072", ["beige"] = "#F5F5DC"
    };

    private static readonly (ColorEnum Color, int R, int G, int B)[] Palette = Enum.GetValues<ColorEnum>()
        .Where(color => color != ColorEnum.Transparent)
        .Select(color => TryRgb(color.ToHex(), out var rgb) ? (color, rgb.R, rgb.G, rgb.B) : (color, -1, -1, -1))
        .Where(entry => entry.Item2 >= 0)
        .ToArray();

    /// <summary>Couleur la plus proche, ou null si le texte n’est pas une couleur reconnue.</summary>
    public static ColorEnum? Match(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        var value = text.Trim();
        if (value.Equals("transparent", StringComparison.OrdinalIgnoreCase) || value.Equals("none", StringComparison.OrdinalIgnoreCase))
            return ColorEnum.Transparent;
        if (Enum.TryParse<ColorEnum>(value, ignoreCase: true, out var named) && Enum.IsDefined(named) && !char.IsAsciiDigit(value[0]))
            return named;
        if (Names.TryGetValue(value, out var hex))
            value = hex;
        if (!TryRgb(value, out var rgb))
            return null;
        if (rgb.A == 0)
            return ColorEnum.Transparent;

        return Palette.MinBy(entry =>
            (entry.R - rgb.R) * (entry.R - rgb.R) + (entry.G - rgb.G) * (entry.G - rgb.G) + (entry.B - rgb.B) * (entry.B - rgb.B)).Color;
    }

    private static bool TryRgb(string hex, out (int R, int G, int B, int A) rgb)
    {
        rgb = default;
        if (!hex.StartsWith('#'))
            return false;
        var digits = hex[1..];
        if (digits.Length is not (6 or 8) || !uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
            return false;
        // #RRGGBB, ou #RRGGBBAA (Graphviz) ; la palette écrit #AARRGGBB seulement pour la transparence.
        rgb = digits.Length == 6
            ? ((int)(value >> 16) & 255, (int)(value >> 8) & 255, (int)value & 255, 255)
            : ((int)(value >> 24) & 255, (int)(value >> 16) & 255, (int)(value >> 8) & 255, (int)value & 255);
        return true;
    }
}
