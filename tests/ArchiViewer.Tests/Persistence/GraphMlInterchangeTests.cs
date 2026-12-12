using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Import;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Persistence;

public sealed class GraphMlInterchangeTests
{
    private static readonly IDiagramSerializer Serializer = TestServices.Serializer;

    [Fact]
    public void AllerRetour_Demo_RedonneLeMemeDiagramme()
    {
        var demo = Serializer.Deserialize(File.ReadAllText(TestServices.DemoPath));

        var result = new GraphMlDiagramImporter().Import(new GraphMlDiagramExporter().Export(demo));

        Assert.False(result.NeedsLayout);
        Assert.Equal(Serializer.Serialize(demo), Serializer.Serialize(result.Document));
    }

    [Fact]
    public void AllerRetour_ImageIconeEtValeursNulles()
    {
        var node = new DiagramNode
        {
            Title = "Base « clients »\n& co", X = 12.5, Y = 0.1, ImageData = [1, 2, 3, 250],
            Shape = DiagramShapeKind.Icon, Icon = "M3 3h18v18H3z"
        };
        var other = new DiagramNode { X = 300, Y = 40 };
        var edge = new DiagramEdge
        {
            SourceId = node.Id, TargetId = other.Id, Routing = EdgeRouting.Manhattan, Waypoints = [new(10, 20.25), new(30, 20.25)],
            SourceAnchor = new EdgeAnchor(NodeSide.Right, -1)
        };
        var document = new DiagramDocument { Title = "Essai", Nodes = [node, other], Edges = [edge] };

        var copy = new GraphMlDiagramImporter().Import(new GraphMlDiagramExporter().Export(document)).Document;

        Assert.Equal(Serializer.Serialize(document), Serializer.Serialize(copy));
    }

    [Fact]
    public void Export_LisibleParLesAutresLogiciels()
    {
        var node = new DiagramNode { Title = "API" };
        var xml = new GraphMlDiagramExporter().Export(new DiagramDocument { Nodes = [node] });

        Assert.Contains("<graphml xmlns=\"http://graphml.graphdrawing.org/xmlns\">", xml);
        Assert.Contains("attr.name=\"label\"", xml);
        Assert.Contains($"<node id=\"{node.Id}\">", xml);
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", xml);
    }

    [Fact]
    public void Import_FichierDUnAutreLogiciel_SansPosition_PoseEnGrille()
    {
        const string xml = """
            <?xml version="1.0"?>
            <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
              <key id="k0" for="node" attr.name="Label" attr.type="string"/>
              <key id="k1" for="node" attr.name="poids" attr.type="double"/>
              <key id="k2" for="edge" attr.name="label" attr.type="string"/>
              <graph edgedefault="undirected">
                <node id="n0"><data key="k0">Web</data><data key="k1">3</data></node>
                <node id="n1"/>
                <edge source="n0" target="n1"><data key="k2">HTTP</data></edge>
                <edge source="n1" target="n0" directed="true"/>
              </graph>
            </graphml>
            """;

        var result = new GraphMlDiagramImporter().Import(xml);

        Assert.True(result.NeedsLayout);
        Assert.Equal(["Web", "n1"], result.Document.Nodes.Select(node => node.Title));
        Assert.Equal(ImportPlacement.Margin, result.Document.Nodes[0].X);
        Assert.Equal("HTTP", result.Document.Edges[0].Label);
        Assert.Equal(EdgeDirection.None, result.Document.Edges[0].Direction);
        Assert.Equal(EdgeDirection.Forward, result.Document.Edges[1].Direction);
        Assert.Equal(result.Document.Nodes[1].Id, result.Document.Edges[1].SourceId);
    }

    [Theory]
    [InlineData("<html/>", "ce n’est pas un fichier GraphML (élément racine « graphml » attendu).")]
    [InlineData("<graphml/>", "le fichier ne contient aucun graphe.")]
    [InlineData("<graphml><graph><node id=\"a\"/><edge source=\"a\" target=\"b\"/></graph></graphml>",
        "l’arête de « a » vers « b » relie un nœud inconnu.")]
    [InlineData("<graphml><graph><node id=\"a\"/><node id=\"a\"/></graph></graphml>", "le nœud « a » est déclaré deux fois.")]
    [InlineData("""<graphml><key id="c" for="node" attr.name="fillColor"/><graph><node id="a"><data key="c">Fuchsia</data></node></graph></graphml>""",
        "valeur « Fuchsia » illisible pour « fillColor » : « Fuchsia » n’est pas une valeur de ColorEnum.")]
    public void Import_FichierInvalide_MessageExact(string xml, string message) =>
        Assert.Equal(message, Assert.Throws<InvalidDataException>(() => new GraphMlDiagramImporter().Import(xml)).Message);

    [Fact]
    public void Import_CouleurParSonNom()
    {
        const string xml = """<graphml><key id="c" for="node" attr.name="FillColor"/><graph><node id="a"><data key="c">Blue300</data></node></graph></graphml>""";

        Assert.Equal(ColorEnum.Blue300, new GraphMlDiagramImporter().Import(xml).Document.Nodes[0].FillColor);
    }
}
