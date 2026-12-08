using System.IO;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence;
using ArchiViewer.Persistence.Export;
using Microsoft.Extensions.DependencyInjection;
using LegacyDocument = Models.Shapes.DiagramDocument;
using LegacyDot = Models.DotExporter;
using LegacySerializer = Models.DiagramSerializer;

namespace ArchiViewer.LegacyComparison.Tests;

/// <summary>Le nouveau sérialiseur et l’export DOT doivent produire exactement les mêmes textes que l’ancien code.</summary>
public sealed class PersistenceEquivalenceTests
{
    private static readonly ServiceProvider Services = new ServiceCollection().AddArchiViewerPersistence().BuildServiceProvider();
    private static readonly IDiagramSerializer Serializer = Services.GetRequiredService<IDiagramSerializer>();
    private static readonly IDiagramExporter Dot = Services.GetRequiredService<IDiagramExporterCatalog>().Get("dot");

    private static string DemoJson => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "Demo-Plateforme-Reservation.json"));

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 25; seed++)
            data.Add(seed);
        return data;
    }

    [Fact]
    public void Demo_MemeJsonEtMemeDot()
    {
        AssertSameOutputs(DemoJson);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void DocumentsAleatoires_MemeJsonEtMemeDot(int seed)
    {
        var legacyJson = LegacySerializer.Serialize(RandomLegacyDocument(new Random(seed)));
        AssertSameOutputs(legacyJson);
    }

    [Fact]
    public void AncienRemplissageTransparent_MemeConversion()
    {
        var json = DemoJson.Replace("\"Filling\": \"Watercolor\"", "\"Filling\": \"Transparent\"", StringComparison.Ordinal);
        AssertSameOutputs(json);
    }

    private static void AssertSameOutputs(string json)
    {
        var legacy = LegacySerializer.Deserialize(json);
        var document = Serializer.Deserialize(json);
        Assert.Equal(LegacySerializer.Serialize(legacy), Serializer.Serialize(document));
        Assert.Equal(LegacyDot.Export(legacy), Dot.Export(document));
    }

    private static LegacyDocument RandomLegacyDocument(Random random)
    {
        var json = Serializer.Serialize(RandomDocument(random));
        return LegacySerializer.Deserialize(json);
    }

    private static DiagramDocument RandomDocument(Random random)
    {
        var nodes = Enumerable.Range(0, random.Next(2, 10)).Select(index => new DiagramNode
        {
            Title = $"Forme {index} \"é\"\n<&>",
            Shape = (DiagramShapeKind)random.Next(4),
            X = Math.Round(random.NextDouble() * 2000, random.Next(4)),
            Y = Math.Round(random.NextDouble() * 2000, random.Next(4)),
            Width = 10 + Math.Round(random.NextDouble() * 300, 1),
            Height = 10 + Math.Round(random.NextDouble() * 200, 1),
            TextAlignment = (ArchiViewer.Domain.Diagrams.DiagramTextAlignment)random.Next(3),
            FillColor = (Domain.Styling.ColorEnum)random.Next(96),
            TextColor = random.Next(3) == 0 ? null : (Domain.Styling.ColorEnum)random.Next(1, 96),
            BorderColor = (Domain.Styling.ColorEnum)random.Next(96),
            BorderStyle = (Domain.Styling.LineStyle)random.Next(6),
            BorderThickness = random.Next(1, 9),
            Filling = (Domain.Styling.FillingStyle)random.Next(1, 4),
            LayerOrder = random.Next(50),
            ImageData = random.Next(5) == 0 ? [1, 2, 3, (byte)random.Next(256)] : null
        }).ToList();
        if (nodes.Count >= 3)
        {
            var group = Guid.NewGuid();
            nodes[0].GroupId = nodes[1].GroupId = group;
        }

        var edges = Enumerable.Range(0, random.Next(0, 12)).Select(_ =>
        {
            var source = nodes[random.Next(nodes.Count)];
            var targets = nodes.Where(node => node.Id != source.Id).OrderBy(_ => random.Next()).Take(random.Next(1, 4)).ToList();
            var edge = new DiagramEdge
            {
                SourceId = source.Id,
                Label = random.Next(2) == 0 ? string.Empty : @"libellé \ ""x""",
                LabelOffsetAlong = Math.Round((random.NextDouble() - 0.5) * 90, 3),
                Direction = (EdgeDirection)random.Next(3),
                Routing = (EdgeRouting)random.Next(3),
                StrokeColor = (Domain.Styling.ColorEnum)random.Next(96),
                StrokeStyle = (Domain.Styling.LineStyle)random.Next(6),
                LayerOrder = random.Next(50),
                ManhattanBendCount = random.Next(1, 3),
                SplinePointOffsetX = random.Next(2) == 0 ? null : 12.5,
            };
            edge.SplinePointOffsetY = edge.SplinePointOffsetX is null ? null : -3;
            edge.SetTargetIds(targets.Select(target => target.Id).ToList());
            return edge;
        }).ToList();

        return new DiagramDocument { Title = "Aléatoire", Nodes = nodes, Edges = edges };
    }
}
