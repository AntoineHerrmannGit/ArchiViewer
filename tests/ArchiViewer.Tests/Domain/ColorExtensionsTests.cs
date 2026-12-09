using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Tests.Domain;

public sealed class ColorExtensionsTests
{
    [Theory]
    [InlineData(ColorEnum.Transparent, "#00000000")]
    [InlineData(ColorEnum.Black, "#212121")]
    [InlineData(ColorEnum.Gray, "#9E9E9E")]
    [InlineData(ColorEnum.Maroon, "#B71C1C")]
    [InlineData(ColorEnum.Sage200, "#A5D6A7")]
    [InlineData(ColorEnum.Purple500, "#4A148C")]
    public void ToHex_RenvoieLaTeinteDeLaPalette(ColorEnum color, string expected) =>
        Assert.Equal(expected, color.ToHex());

    [Fact]
    public void ToHex_DefinitToutesLesCouleurs()
    {
        foreach (var color in Enum.GetValues<ColorEnum>())
            Assert.StartsWith("#", color.ToHex());
    }

    [Theory]
    [InlineData(ColorEnum.Navy, ColorEnum.Blue500)]
    [InlineData(ColorEnum.Gold, ColorEnum.Amber400)]
    [InlineData(ColorEnum.Teal300, ColorEnum.Teal300)]
    public void ToPaletteColor_ConvertitLesAlias(ColorEnum color, ColorEnum expected) =>
        Assert.Equal(expected, color.ToPaletteColor());

    [Theory]
    [InlineData("#a5d6a7", ColorEnum.Sage200)]
    [InlineData("#64836A", ColorEnum.Sage500)]
    [InlineData("#FF0000", ColorEnum.Red)]
    public void FromHex_AccepteLesTeintesActuellesEtAnciennes(string hex, ColorEnum expected) =>
        Assert.Equal(expected, hex.FromHex());

    [Fact]
    public void FromHex_RefuseUneCouleurInconnue() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => "#123456".FromHex());

    [Fact]
    public void GetContrastRatio_NoirSurBlancVaut21() =>
        Assert.Equal(21, ColorExtensions.GetContrastRatio("#000000", "#FFFFFF"), 6);

    [Theory]
    [InlineData("#303B35", "#FFFDF8")]
    [InlineData("#E8EDF5", "#17211A")]
    public void GetBestContrastingHex_ChoisitLaTeinteDouceLaPlusContrastee(string reference, string expected) =>
        Assert.Equal(expected, ColorExtensions.GetBestContrastingHex(reference));

    [Fact]
    public void HasSufficientTextContrast_RefuseLeTransparent() =>
        Assert.False(ColorEnum.Transparent.HasSufficientTextContrast("#FFFFFF"));
}
