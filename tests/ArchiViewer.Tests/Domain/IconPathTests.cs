using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Tests.Domain;

public sealed class IconPathTests
{
    [Theory]
    [InlineData("M0 0L24 24")]
    [InlineData("M4 4h16v6H4z M7 7h.01")]
    [InlineData("M4 6a8 3 0 1 0 16 0a8 3 0 1 0 -16 0")]
    [InlineData("M13 2L4 14h7l-1 8l9-12h-7z")]
    [InlineData("m1,2 c1 2 3 4 5 6 s1 2 3 4 q1 2 3 4 t5 6 Z")]
    [InlineData("M1e1 2.5E-1 L-3 +4")]
    [InlineData("M0 0 L1 1 2 2 3 3")]
    public void TracesValides(string data) => Assert.True(IconPath.IsValid(data));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("L0 0")]
    [InlineData("M0")]
    [InlineData("M0 0 L1")]
    [InlineData("M0 0 X1 1")]
    [InlineData("M0 0 a1 1 0 2 0 3 3")]
    [InlineData("M0 0 L. 1")]
    [InlineData("M0 0 L1e 1")]
    [InlineData("M0 0 H")]
    public void TracesInvalides(string? data) => Assert.False(IconPath.IsValid(data));

    [Fact]
    public void TraceTropLong_Refuse() =>
        Assert.False(IconPath.IsValid("M0 0" + string.Concat(Enumerable.Repeat(" L1 1", IconPath.MaximumLength / 5))));
}
