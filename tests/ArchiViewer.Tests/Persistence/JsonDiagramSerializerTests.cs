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
        Assert.DoesNotContain("AdditionalTargetIds", json);
        Assert.DoesNotContain("HasMultipleTargets", json);
        Assert.DoesNotContain("IsText", json);
        Assert.DoesNotContain("HasImage", json);
    }

    [Fact]
    public void Serialize_EcritLesCiblesSupplementairesQuandElleExistent()
    {
        var (a, b, c) = (new DiagramNode(), new DiagramNode(), new DiagramNode());
        var edge = new DiagramEdge { SourceId = a.Id, TargetId = b.Id, AdditionalTargetIds = [c.Id] };
        var json = Serializer.Serialize(new DiagramDocument { Nodes = [a, b, c], Edges = [edge] });
        Assert.Contains("\"AdditionalTargetIds\": [", json);
        Assert.Equal([b.Id, c.Id], Serializer.Deserialize(json).Edges[0].GetTargetIds());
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
    [InlineData("\"Transparent\"")]
    [InlineData("\"transparent\"")]
    [InlineData("0")]
    public void AncienRemplissageTransparent_DevientUniTransparent(string filling)
    {
        var json = $$"""
            { "Version": 1, "Title": "T", "Nodes": [ { "Id": "{{Guid.NewGuid()}}", "Title": "A", "Filling": {{filling}}, "FillColor": "Red300" } ], "Edges": [] }
            """;
        var node = Serializer.Deserialize(json).Nodes[0];
        Assert.Equal(FillingStyle.Solid, node.Filling);
        Assert.Equal(ColorEnum.Transparent, node.FillColor);
    }

    [Fact]
    public void AncienRemplissageTransparent_SansCouleur_AjouteUneCouleurTransparente()
    {
        var json = $$"""
            { "Version": 1, "Title": "T", "Nodes": [ { "Id": "{{Guid.NewGuid()}}", "Title": "A", "Filling": "Transparent" } ], "Edges": [] }
            """;
        Assert.Equal(ColorEnum.Transparent, Serializer.Deserialize(json).Nodes[0].FillColor);
    }

    [Fact]
    public void AncienRemplissageTransparent_CouleurInvalide_ResteRefusee()
    {
        var json = $$"""
            { "Version": 1, "Title": "T", "Nodes": [ { "Id": "{{Guid.NewGuid()}}", "Title": "A", "Filling": "Transparent", "FillColor": 999 } ], "Edges": [] }
            """;
        Assert.Throws<InvalidDataException>(() => Serializer.Deserialize(json));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[1, 2]")]
    [InlineData("null")]
    [InlineData("{ \"Version\": 2, \"Title\": \"T\", \"Nodes\": [], \"Edges\": [] }")]
    [InlineData("{ \"Version\": 1, \"Title\": \"T\", \"Nodes\": [ { \"Shape\": \"Hexagon\" } ], \"Edges\": [] }")]
    public void Deserialize_RefuseUnContenuInvalide(string json) =>
        Assert.Throws<InvalidDataException>(() => Serializer.Deserialize(json));
}
