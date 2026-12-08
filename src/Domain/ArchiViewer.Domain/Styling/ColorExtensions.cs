namespace ArchiViewer.Domain.Styling;

/// <summary>Conversions des couleurs nommées (hexadécimal, palette) et calculs de contraste.</summary>
public static class ColorExtensions
{
    public const double MinimumTextContrast = 4.5;

    public static bool HasSufficientTextContrast(this ColorEnum textColor, string backgroundHex) =>
        textColor != ColorEnum.Transparent &&
        GetContrastRatio(textColor.ToHex(), backgroundHex) >= MinimumTextContrast;

    public static string GetReadableTextHex(string backgroundHex) =>
        GetBestContrastingHex(backgroundHex);

    public static string GetBestContrastingHex(string referenceHex)
    {
        const string softDark = "#17211A";
        const string softLight = "#FFFDF8";
        var darkContrast = GetContrastRatio(softDark, referenceHex);
        var lightContrast = GetContrastRatio(softLight, referenceHex);
        if (Math.Max(darkContrast, lightContrast) >= MinimumTextContrast)
            return darkContrast >= lightContrast ? softDark : softLight;

        return GetContrastRatio("#000000", referenceHex) >= GetContrastRatio("#FFFFFF", referenceHex)
            ? "#000000"
            : "#FFFFFF";
    }

    public static double GetContrastRatio(string firstHex, string secondHex)
    {
        var firstLuminance = GetRelativeLuminance(firstHex);
        var secondLuminance = GetRelativeLuminance(secondHex);
        var lighter = Math.Max(firstLuminance, secondLuminance);
        var darker = Math.Min(firstLuminance, secondLuminance);
        return (lighter + 0.05) / (darker + 0.05);
    }

    public static string ToHex(this ColorEnum color) => color switch
    {
        ColorEnum.Transparent => "#00000000",
        ColorEnum.Black => ColorEnum.Graphite500.ToHex(),
        ColorEnum.White => ColorEnum.Graphite100.ToHex(),
        ColorEnum.Gray => ColorEnum.Graphite300.ToHex(),
        ColorEnum.Red or ColorEnum.Maroon => ColorEnum.Red500.ToHex(),
        ColorEnum.Green => ColorEnum.Sage500.ToHex(),
        ColorEnum.Blue or ColorEnum.Navy => ColorEnum.Blue500.ToHex(),
        ColorEnum.Yellow => ColorEnum.Yellow400.ToHex(),
        ColorEnum.Orange => ColorEnum.Orange400.ToHex(),
        ColorEnum.Purple => ColorEnum.Purple500.ToHex(),
        ColorEnum.Pink => ColorEnum.Rose300.ToHex(),
        ColorEnum.Brown => ColorEnum.Terracotta500.ToHex(),
        ColorEnum.Cyan => ColorEnum.Cyan300.ToHex(),
        ColorEnum.Magenta => ColorEnum.Purple400.ToHex(),
        ColorEnum.Lime => ColorEnum.Lime400.ToHex(),
        ColorEnum.Teal => ColorEnum.Teal500.ToHex(),
        ColorEnum.Olive => ColorEnum.Lime500.ToHex(),
        ColorEnum.Silver => ColorEnum.Graphite200.ToHex(),
        ColorEnum.Gold => ColorEnum.Amber400.ToHex(),
        ColorEnum.Sage100 => "#E8F5E9",
        ColorEnum.Sage200 => "#A5D6A7",
        ColorEnum.Sage300 => "#66BB6A",
        ColorEnum.Sage400 => "#2E7D32",
        ColorEnum.Sage500 => "#1B5E20",
        ColorEnum.Teal100 => "#E0F2F1",
        ColorEnum.Teal200 => "#80CBC4",
        ColorEnum.Teal300 => "#26A69A",
        ColorEnum.Teal400 => "#00897B",
        ColorEnum.Teal500 => "#004D40",
        ColorEnum.Blue100 => "#E3F2FD",
        ColorEnum.Blue200 => "#90CAF9",
        ColorEnum.Blue300 => "#42A5F5",
        ColorEnum.Blue400 => "#1565C0",
        ColorEnum.Blue500 => "#0D47A1",
        ColorEnum.Lavender100 => "#EDE7F6",
        ColorEnum.Lavender200 => "#B39DDB",
        ColorEnum.Lavender300 => "#7E57C2",
        ColorEnum.Lavender400 => "#5E35B1",
        ColorEnum.Lavender500 => "#311B92",
        ColorEnum.Rose100 => "#FCE4EC",
        ColorEnum.Rose200 => "#F48FB1",
        ColorEnum.Rose300 => "#EC407A",
        ColorEnum.Rose400 => "#D81B60",
        ColorEnum.Rose500 => "#880E4F",
        ColorEnum.Terracotta100 => "#FBE9E7",
        ColorEnum.Terracotta200 => "#FFAB91",
        ColorEnum.Terracotta300 => "#FF7043",
        ColorEnum.Terracotta400 => "#E64A19",
        ColorEnum.Terracotta500 => "#BF360C",
        ColorEnum.Amber100 => "#FFF8E1",
        ColorEnum.Amber200 => "#FFE082",
        ColorEnum.Amber300 => "#FFC107",
        ColorEnum.Amber400 => "#FF8F00",
        ColorEnum.Amber500 => "#FF6F00",
        ColorEnum.Graphite100 => "#F5F5F5",
        ColorEnum.Graphite200 => "#E0E0E0",
        ColorEnum.Graphite300 => "#9E9E9E",
        ColorEnum.Graphite400 => "#616161",
        ColorEnum.Graphite500 => "#212121",
        ColorEnum.Red100 => "#FFEBEE",
        ColorEnum.Red200 => "#EF9A9A",
        ColorEnum.Red300 => "#EF5350",
        ColorEnum.Red400 => "#E53935",
        ColorEnum.Red500 => "#B71C1C",
        ColorEnum.Orange100 => "#FFF3E0",
        ColorEnum.Orange200 => "#FFCC80",
        ColorEnum.Orange300 => "#FFA726",
        ColorEnum.Orange400 => "#FB8C00",
        ColorEnum.Orange500 => "#E65100",
        ColorEnum.Yellow100 => "#FFFDE7",
        ColorEnum.Yellow200 => "#FFF59D",
        ColorEnum.Yellow300 => "#FFEE58",
        ColorEnum.Yellow400 => "#FDD835",
        ColorEnum.Yellow500 => "#F9A825",
        ColorEnum.Lime100 => "#F9FBE7",
        ColorEnum.Lime200 => "#DCE775",
        ColorEnum.Lime300 => "#C0CA33",
        ColorEnum.Lime400 => "#9E9D24",
        ColorEnum.Lime500 => "#827717",
        ColorEnum.Cyan100 => "#E0F7FA",
        ColorEnum.Cyan200 => "#80DEEA",
        ColorEnum.Cyan300 => "#26C6DA",
        ColorEnum.Cyan400 => "#00ACC1",
        ColorEnum.Cyan500 => "#006064",
        ColorEnum.Indigo100 => "#E8EAF6",
        ColorEnum.Indigo200 => "#9FA8DA",
        ColorEnum.Indigo300 => "#5C6BC0",
        ColorEnum.Indigo400 => "#3949AB",
        ColorEnum.Indigo500 => "#1A237E",
        ColorEnum.Purple100 => "#F3E5F5",
        ColorEnum.Purple200 => "#CE93D8",
        ColorEnum.Purple300 => "#AB47BC",
        ColorEnum.Purple400 => "#8E24AA",
        ColorEnum.Purple500 => "#4A148C",
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, null)
    };

    public static ColorEnum ToPaletteColor(this ColorEnum color) => color switch
    {
        ColorEnum.Black => ColorEnum.Graphite500,
        ColorEnum.White => ColorEnum.Graphite100,
        ColorEnum.Gray => ColorEnum.Graphite300,
        ColorEnum.Red or ColorEnum.Maroon => ColorEnum.Red500,
        ColorEnum.Green => ColorEnum.Sage500,
        ColorEnum.Blue or ColorEnum.Navy => ColorEnum.Blue500,
        ColorEnum.Yellow => ColorEnum.Yellow400,
        ColorEnum.Orange => ColorEnum.Orange400,
        ColorEnum.Purple => ColorEnum.Purple500,
        ColorEnum.Pink => ColorEnum.Rose300,
        ColorEnum.Brown => ColorEnum.Terracotta500,
        ColorEnum.Cyan => ColorEnum.Cyan300,
        ColorEnum.Magenta => ColorEnum.Purple400,
        ColorEnum.Lime => ColorEnum.Lime400,
        ColorEnum.Teal => ColorEnum.Teal500,
        ColorEnum.Olive => ColorEnum.Lime500,
        ColorEnum.Silver => ColorEnum.Graphite200,
        ColorEnum.Gold => ColorEnum.Amber400,
        _ => color
    };

    public static ColorEnum FromHex(this string hex)
    {
        var normalized = (hex ?? string.Empty).Trim().ToUpperInvariant();
        foreach (var color in Enum.GetValues<ColorEnum>())
        {
            if (string.Equals(color.ToHex(), normalized, StringComparison.Ordinal))
                return color;
        }

        return normalized switch
        {
            "#EDF3EC" => ColorEnum.Sage100,
            "#D8E6D7" => ColorEnum.Sage200,
            "#B9D2BB" => ColorEnum.Sage300,
            "#91B095" => ColorEnum.Sage400,
            "#64836A" => ColorEnum.Sage500,
            "#E7F2F0" => ColorEnum.Teal100,
            "#CCE4DF" => ColorEnum.Teal200,
            "#A6D0C8" => ColorEnum.Teal300,
            "#78B0A6" => ColorEnum.Teal400,
            "#4D857C" => ColorEnum.Teal500,
            "#EAF0F6" => ColorEnum.Blue100,
            "#D4E1EC" => ColorEnum.Blue200,
            "#B5C9DA" => ColorEnum.Blue300,
            "#8EAAC0" => ColorEnum.Blue400,
            "#627F98" => ColorEnum.Blue500,
            "#F1EDF5" => ColorEnum.Lavender100,
            "#DED6E8" => ColorEnum.Lavender200,
            "#C4B7D7" => ColorEnum.Lavender300,
            "#A08BB9" => ColorEnum.Lavender400,
            "#78648E" => ColorEnum.Lavender500,
            "#F6ECEB" => ColorEnum.Rose100,
            "#EDD2D0" => ColorEnum.Rose200,
            "#DDB2B1" => ColorEnum.Rose300,
            "#C38A8B" => ColorEnum.Rose400,
            "#995F64" => ColorEnum.Rose500,
            "#F5ECE7" => ColorEnum.Terracotta100,
            "#EBD4C7" => ColorEnum.Terracotta200,
            "#D9B6A1" => ColorEnum.Terracotta300,
            "#BF9278" => ColorEnum.Terracotta400,
            "#966E56" => ColorEnum.Terracotta500,
            "#F7F2E3" => ColorEnum.Amber100,
            "#EDE1BF" => ColorEnum.Amber200,
            "#DBC98E" => ColorEnum.Amber300,
            "#C2A866" => ColorEnum.Amber400,
            "#947D47" => ColorEnum.Amber500,
            "#F5F5F0" => ColorEnum.Graphite100,
            "#E3E6E0" => ColorEnum.Graphite200,
            "#C9D0C9" => ColorEnum.Graphite300,
            "#9DA99F" => ColorEnum.Graphite400,
            "#66746A" => ColorEnum.Graphite500,
            "#000000" => ColorEnum.Black,
            "#FFFFFF" => ColorEnum.White,
            "#808080" => ColorEnum.Gray,
            "#FF0000" => ColorEnum.Red,
            "#00FF00" => ColorEnum.Green,
            "#0000FF" => ColorEnum.Blue,
            "#FFFF00" => ColorEnum.Yellow,
            "#FFA500" => ColorEnum.Orange,
            "#800080" => ColorEnum.Purple,
            "#FFC0CB" => ColorEnum.Pink,
            "#A52A2A" => ColorEnum.Brown,
            "#00FFFF" => ColorEnum.Cyan,
            "#FF00FF" => ColorEnum.Magenta,
            "#80FF00" => ColorEnum.Lime,
            "#008080" => ColorEnum.Teal,
            "#000080" => ColorEnum.Navy,
            "#800000" => ColorEnum.Maroon,
            "#808000" => ColorEnum.Olive,
            "#C0C0C0" => ColorEnum.Silver,
            "#FFD700" => ColorEnum.Gold,
            _ => throw new ArgumentOutOfRangeException(nameof(hex), hex, null)
        };
    }

    private static double GetRelativeLuminance(string hex)
    {
        var normalized = hex.Trim();
        if (normalized.Length != 7 || normalized[0] != '#')
            throw new ArgumentException("Une couleur RVB à six chiffres hexadécimaux est attendue.", nameof(hex));

        var red = ToLinearComponent(normalized, 1);
        var green = ToLinearComponent(normalized, 3);
        var blue = ToLinearComponent(normalized, 5);
        return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
    }

    private static double ToLinearComponent(string hex, int offset)
    {
        var component = Convert.ToInt32(hex.Substring(offset, 2), 16) / 255d;
        return component <= 0.04045
            ? component / 12.92
            : Math.Pow((component + 0.055) / 1.055, 2.4);
    }
}
