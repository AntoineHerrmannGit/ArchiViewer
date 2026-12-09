using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Persistence;

public sealed class JsonDiagramSerializerTests
{
    private static readonly IDiagramSerializer Serializer = TestServices.Serializer;

    [Fact]
    public void Demo_ChargerPuisReenregistrer_RedonneLeMemeJson()
    {
        var original = File.ReadAllText(TestServices.DemoPath);
        var document = Serializer.Deserialize(original);
        Assert.Equal(TestServices.NormalizeLineEndings(original), TestServices.NormalizeLineEndings(Serializer.Serialize(document)));
    }

    [Fact]
    public void Serialize_EcritLesEnumerationsEnTexteEtOmetLesProprietesCalculees()
    {
        var (a, b) = (new DiagramNode(), new DiagramNode());
        var edge = new DiagramEdge { SourceId = a.Id, TargetId = b.Id };
        var json = Serializer.Serialize(new DiagramDocument { Nodes = [a, b], Edges = [edge] });

        Assert.Contains("\"Shape\": \"Rectangle\"", json);
        Assert.Contains("\"Filling\": \"Solid\"", json);
        Assert.Contains("\"TextColor\": null", json);
        Assert.DoesNotContain("Version", json);
        Assert.DoesNotContain("IsText", json);
        Assert.DoesNotContain("HasImage", json);
    }

    [Fact]
    public void Serialize_RefuseUnDocumentInvalide() =>
        Assert.Throws<InvalidDataException>(() => Serializer.Serialize(new DiagramDocument { Title = " " }));

    [Fact]
    public void AllerRetour_ConserveImageEtGroupes()
    {
        var group = Guid.NewGuid();
        var a = new DiagramNode { ImageData = [1, 2, 3], GroupId = group, TextColor = ColorEnum.Red300 };
        var b = new DiagramNode { GroupId = group };
        var copy = Serializer.Deserialize(Serializer.Serialize(new DiagramDocument { Nodes = [a, b] }));
        Assert.Equal(new byte[] { 1, 2, 3 }, copy.Nodes[0].ImageData);
        Assert.Equal(group, copy.Nodes[1].GroupId);
        Assert.Equal(ColorEnum.Red300, copy.Nodes[0].TextColor);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[1, 2]")]
    [InlineData("null")]
    [InlineData("{ \"Title\": \"T\", \"Nodes\": [] }")]
    public void Deserialize_RefuseUnContenuInvalide(string json) =>
        Assert.Throws<InvalidDataException>(() => Serializer.Deserialize(json));

    /// <summary>Un seul format : chaque écart au JSON écrit par l’application fait refuser le fichier.</summary>
    public static TheoryData<string, Func<string, string>> StrictFormatCases() => new()
    {
        { "ancien numéro de version", json => json.Replace("{\n  \"Title\"", "{\n  \"Version\": 2,\n  \"Title\"") },
        { "propriété inconnue", json => json.Replace("\"Shape\":", "\"AdditionalTargetIds\": [],\n      \"Shape\":") },
        { "propriété calculée", json => json.Replace("\"Shape\":", "\"IsText\": false,\n      \"Shape\":") },
        { "propriété manquante", json => json.Replace("\"ShowBodySeparator\": true,", "") },
        { "énumération en nombre", json => json.Replace("\"Filling\": \"Solid\"", "\"Filling\": 0") },
        { "ancien remplissage transparent", json => json.Replace("\"Filling\": \"Solid\"", "\"Filling\": \"Transparent\"") },
        { "casse différente", json => json.Replace("\"Title\": \"Forme\"", "\"title\": \"Forme\"") },
    };

    [Theory]
    [MemberData(nameof(StrictFormatCases))]
    public void Deserialize_RefuseToutEcartAuFormat(string _, Func<string, string> alter)
    {
        var json = TestServices.NormalizeLineEndings(
            Serializer.Serialize(new DiagramDocument { Title = "T", Nodes = [new DiagramNode { Title = "Forme" }] }));
        Serializer.Deserialize(json);

        var altered = alter(json);
        Assert.NotEqual(json, altered);
        Assert.Throws<InvalidDataException>(() => Serializer.Deserialize(altered));
    }
}
