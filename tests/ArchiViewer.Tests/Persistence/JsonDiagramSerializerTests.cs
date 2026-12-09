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
        Assert.DoesNotContain("AdditionalTargetIds", json);
        Assert.DoesNotContain("IsText", json);
        Assert.DoesNotContain("HasImage", json);
    }

    [Fact]
    public void Deserialize_AncienLienMultiCibles_DevientUnLienSimpleParCible()
    {
        var (a, b, c, d) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var edgeId = Guid.NewGuid();
        var other = Guid.NewGuid();
        string Node(Guid id) => $$"""{ "Id": "{{id}}", "Title": "F", "Shape": "Rectangle", "X": 0, "Y": 0, "Width": 10, "Height": 10 }""";
        var json = $$"""
            { "Version": 1, "Title": "Ancien", "Nodes": [ {{Node(a)}}, {{Node(b)}}, {{Node(c)}}, {{Node(d)}} ],
              "Edges": [
                { "Id": "{{edgeId}}", "SourceId": "{{a}}", "TargetId": "{{b}}", "AdditionalTargetIds": [ "{{c}}", "{{b}}", "{{d}}" ],
                  "Label": "Flux", "Routing": "Spline", "StrokeColor": "Red", "SplinePointOffsetX": 5, "SplinePointOffsetY": 6,
                  "LabelOffsetAlong": 10 },
                { "Id": "{{other}}", "SourceId": "{{b}}", "TargetId": "{{c}}" } ] }
            """;

        var edges = Serializer.Deserialize(json).Edges;
        var again = Serializer.Deserialize(json).Edges;

        Assert.Equal(4, edges.Count);
        Assert.Equal([b, c, d, c], edges.Select(edge => edge.TargetId));
        Assert.Equal([a, a, a, b], edges.Select(edge => edge.SourceId));
        Assert.Equal(edgeId, edges[0].Id);
        Assert.Equal(other, edges[3].Id);
        Assert.Equal(edges.Count, edges.Select(edge => edge.Id).Distinct().Count());
        Assert.Equal(edges.Select(edge => edge.Id), again.Select(edge => edge.Id));
        Assert.All(edges.Take(3), edge =>
        {
            Assert.Equal("Flux", edge.Label);
            Assert.Equal(EdgeRouting.Spline, edge.Routing);
            Assert.Equal(ColorEnum.Red, edge.StrokeColor);
            Assert.Null(edge.SplinePointOffsetX);
            Assert.Equal(0, edge.LabelOffsetAlong);
        });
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
