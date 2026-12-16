using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Import;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Persistence;

/// <summary>Chaque type de forme survit à l’enregistrement et aux échanges sans perte (JSON, GraphML, CSV).</summary>
public sealed class AllShapesInterchangeTests
{
    private static readonly IDiagramSerializer Serializer = TestServices.Serializer;

    private static DiagramDocument AllShapes()
    {
        var nodes = Enum.GetValues<DiagramShapeKind>()
            .Select((shape, index) =>
            {
                var node = shape == DiagramShapeKind.Icon
                    ? new DiagramNode { Shape = shape, Title = "Icône", Icon = "M3 3h18v18H3z" }
                    : DiagramNodeFactory.Create(shape, shape.ToString());
                node.X = index * 200;
                node.Y = 40;
                return node;
            })
            .ToList();
        return new DiagramDocument { Title = "Toutes les formes", Nodes = nodes };
    }

    [Fact]
    public void Json_AllerRetour()
    {
        var document = AllShapes();
        var json = Serializer.Serialize(document);

        Assert.Equal(json, Serializer.Serialize(Serializer.Deserialize(json)));
        Assert.Contains("\"Shape\": \"Cylinder\"", json);
    }

    [Fact]
    public void GraphMl_AllerRetour()
    {
        var document = AllShapes();

        var copy = new GraphMlDiagramImporter().Import(new GraphMlDiagramExporter().Export(document)).Document;

        Assert.Equal(Serializer.Serialize(document), Serializer.Serialize(copy));
    }

    [Fact]
    public void Csv_AllerRetour()
    {
        var document = AllShapes();

        var copy = new CsvDiagramImporter().Import(new CsvDiagramExporter().Export(document)).Document;

        Assert.Equal(Serializer.Serialize(document), Serializer.Serialize(copy));
    }
}
