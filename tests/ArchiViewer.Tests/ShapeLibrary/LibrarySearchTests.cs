using ArchiViewer.Domain.Styling;
using ArchiViewer.ShapeLibrary;
using ArchiViewer.ShapeLibrary.Icons;

namespace ArchiViewer.Tests.ShapeLibrary;

public sealed class LibrarySearchTests
{
    private static readonly ShapeTemplate[] Templates =
    [
        new IconTemplate("t.decision", "Décision", ShapeIcons.Diamond, ColorEnum.Blue400),
        new IconTemplate("t.tests", "Tests", ShapeIcons.Tests, ColorEnum.Teal400, "qualité")
    ];

    private static string[] Find(string search, string library = "Décisions et pipelines") =>
        [.. LibrarySearch.Filter(Templates, template => template, library, search).Select(template => template.Name)];

    [Fact]
    public void ModeleTrouveDirectement_PasseAvantLeNomDeLaBibliotheque() =>
        Assert.Equal(["Décision"], Find("decision"));

    [Theory]
    [InlineData("decisions")]
    [InlineData("  Décisions ET ")]
    public void DebutDuNomDeLaBibliotheque_TousLesModeles(string search) =>
        Assert.Equal(["Décision", "Tests"], Find(search));

    [Theory]
    [InlineData("pipelines")]
    [InlineData("zzz")]
    public void MotAuMilieuDuNom_OuInconnu_Rien(string search) =>
        Assert.Empty(Find(search));

    [Fact]
    public void MotCle_TrouveLeModele() =>
        Assert.Equal(["Tests"], Find("qualite"));
}
