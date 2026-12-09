namespace ArchiViewer.Domain.Styling;

/// <summary>Palette proposée à l’utilisateur, dans l’ordre d’affichage.</summary>
public static class ColorPalette
{
    public static IReadOnlyList<ColorFamily> Families { get; } =
    [
        new("Rouge", [ColorEnum.Red100, ColorEnum.Red200, ColorEnum.Red300, ColorEnum.Red400, ColorEnum.Red500]),
        new("Rose", [ColorEnum.Rose100, ColorEnum.Rose200, ColorEnum.Rose300, ColorEnum.Rose400, ColorEnum.Rose500]),
        new("Terre cuite", [ColorEnum.Terracotta100, ColorEnum.Terracotta200, ColorEnum.Terracotta300, ColorEnum.Terracotta400, ColorEnum.Terracotta500]),
        new("Orange", [ColorEnum.Orange100, ColorEnum.Orange200, ColorEnum.Orange300, ColorEnum.Orange400, ColorEnum.Orange500]),
        new("Ambre", [ColorEnum.Amber100, ColorEnum.Amber200, ColorEnum.Amber300, ColorEnum.Amber400, ColorEnum.Amber500]),
        new("Jaune", [ColorEnum.Yellow100, ColorEnum.Yellow200, ColorEnum.Yellow300, ColorEnum.Yellow400, ColorEnum.Yellow500]),
        new("Citron vert", [ColorEnum.Lime100, ColorEnum.Lime200, ColorEnum.Lime300, ColorEnum.Lime400, ColorEnum.Lime500]),
        new("Vert", [ColorEnum.Sage100, ColorEnum.Sage200, ColorEnum.Sage300, ColorEnum.Sage400, ColorEnum.Sage500]),
        new("Bleu sarcelle", [ColorEnum.Teal100, ColorEnum.Teal200, ColorEnum.Teal300, ColorEnum.Teal400, ColorEnum.Teal500]),
        new("Cyan", [ColorEnum.Cyan100, ColorEnum.Cyan200, ColorEnum.Cyan300, ColorEnum.Cyan400, ColorEnum.Cyan500]),
        new("Bleu brume", [ColorEnum.Blue100, ColorEnum.Blue200, ColorEnum.Blue300, ColorEnum.Blue400, ColorEnum.Blue500]),
        new("Indigo", [ColorEnum.Indigo100, ColorEnum.Indigo200, ColorEnum.Indigo300, ColorEnum.Indigo400, ColorEnum.Indigo500]),
        new("Lavande", [ColorEnum.Lavender100, ColorEnum.Lavender200, ColorEnum.Lavender300, ColorEnum.Lavender400, ColorEnum.Lavender500]),
        new("Violet", [ColorEnum.Purple100, ColorEnum.Purple200, ColorEnum.Purple300, ColorEnum.Purple400, ColorEnum.Purple500]),
        new("Graphite", [ColorEnum.Graphite100, ColorEnum.Graphite200, ColorEnum.Graphite300, ColorEnum.Graphite400, ColorEnum.Graphite500])
    ];

    /// <summary>Famille contenant la couleur (après conversion des alias), ou null.</summary>
    public static ColorFamily? FindFamily(ColorEnum? color)
    {
        if (color is not { } value)
            return null;

        var paletteColor = value.ToPaletteColor();
        return Families.FirstOrDefault(family => family.Shades.Contains(paletteColor));
    }
}
