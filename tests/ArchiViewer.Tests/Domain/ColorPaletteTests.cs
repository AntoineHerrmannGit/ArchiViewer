using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Tests.Domain;

public sealed class ColorPaletteTests
{
    [Fact]
    public void Families_ContientQuinzeFamillesDeCinqTeintes()
    {
        Assert.Equal(15, ColorPalette.Families.Count);
        Assert.All(ColorPalette.Families, family => Assert.Equal(5, family.Shades.Count));
    }

    [Fact]
    public void FindFamily_TrouveLaFamilleDUnAlias() =>
        Assert.Equal("Bleu brume", ColorPalette.FindFamily(ColorEnum.Navy)?.Name);

    [Fact]
    public void FindFamily_RenvoieNullPourLeTransparent() =>
        Assert.Null(ColorPalette.FindFamily(ColorEnum.Transparent));

    [Fact]
    public void Famille_TeinteParDefautEtNoms()
    {
        var red = ColorPalette.Families[0];
        Assert.Equal(ColorEnum.Red300, red.DefaultShade);
        Assert.Equal("Rouge 300", red.GetShadeName(2));
    }
}
