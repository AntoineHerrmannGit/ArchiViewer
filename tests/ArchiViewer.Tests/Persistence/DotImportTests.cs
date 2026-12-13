using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Import;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Persistence;

public sealed class DotImportTests
{
    private static DiagramDocument Import(string dot) => new DotDiagramImporter().Import(dot).Document;

    [Theory]
    [InlineData(DiagramShapeKind.Triangle, "triangle")]
    [InlineData(DiagramShapeKind.Hexagon, "hexagon")]
    [InlineData(DiagramShapeKind.Octagon, "octagon")]
    [InlineData(DiagramShapeKind.Parallelogram, "parallelogram")]
    [InlineData(DiagramShapeKind.Cylinder, "cylinder")]
    [InlineData(DiagramShapeKind.Document, "tab")]
    public void NouvellesFormes_AllerRetourDot(DiagramShapeKind shape, string dotShape)
    {
        var node = DiagramNodeFactory.Create(shape, "Forme");
        var dot = new DotDiagramExporter().Export(new DiagramDocument { Nodes = [node] });

        Assert.Contains($"shape={dotShape}", dot);
        Assert.Equal(shape, Assert.Single(Import(dot).Nodes).Shape);
    }

    [Fact]
    public void Chaines_AttributsParDefaut_EtCommentaires()
    {
        var document = Import("""
            // Exemple
            digraph G {
              node [shape=box, style=filled, fillcolor="#90CAF9"];
              /* liens */
              a -> b -> c [label="appel", style=dashed];
              c -> a [dir=both]
              # ligne de préprocesseur
              d [label="Base\nde données", shape=cylinder];
            }
            """);

        Assert.Equal(["a", "b", "c", "Base\nde données"], document.Nodes.Select(node => node.Title));
        Assert.Equal(
            [DiagramShapeKind.Rectangle, DiagramShapeKind.Rectangle, DiagramShapeKind.Rectangle, DiagramShapeKind.Cylinder],
            document.Nodes.Select(node => node.Shape));
        Assert.Equal(3, document.Edges.Count);
        Assert.All(document.Edges.Take(2), edge => Assert.Equal(("appel", LineStyle.Dashed), (edge.Label, edge.StrokeStyle)));
        Assert.Equal(EdgeDirection.Both, document.Edges[2].Direction);
        Assert.Equal(ColorEnum.Blue200, document.Nodes[0].FillColor);
    }

    [Fact]
    public void GrapheNonOriente_SensInverse_FormesEtSousGraphes()
    {
        var document = Import("""
            strict graph {
              label = "Système";
              subgraph cluster_front { web; mobile }
              subgraph cluster_seul { api [shape=ellipse] }
              web -- api;
              api -- db [dir=back];
              d [shape=diamond]; t [shape=plaintext]; n [shape=record, label="{Note|ligne 1|ligne 2}"];
            }
            """);

        Assert.Equal("Système", document.Title);
        var web = document.Nodes.Single(node => node.Title == "web");
        var mobile = document.Nodes.Single(node => node.Title == "mobile");
        Assert.NotNull(web.GroupId);
        Assert.Equal(web.GroupId, mobile.GroupId);
        Assert.Null(document.Nodes.Single(node => node.Title == "api").GroupId); // groupe d’une seule forme
        Assert.Equal(EdgeDirection.None, document.Edges[0].Direction);
        Assert.Equal(document.Nodes.Single(node => node.Title == "db").Id, document.Edges[1].SourceId);
        Assert.Equal(DiagramShapeKind.Diamond, document.Nodes.Single(node => node.Title == "d").Shape);
        Assert.Equal(DiagramShapeKind.Text, document.Nodes.Single(node => node.Title == "t").Shape);
        var note = document.Nodes.Single(node => node.Title == "Note");
        Assert.Equal((DiagramShapeKind.Note, "ligne 1\nligne 2"), (note.Shape, note.Body));
    }

    [Fact]
    public void AllerRetour_Export_GardePositionsFormesEtLiens()
    {
        var a = new DiagramNode { Title = "Client \"VIP\"", X = 100, Y = 80, FillColor = ColorEnum.Teal300 };
        var b = new DiagramNode { Title = "Serveur", Shape = DiagramShapeKind.Ellipse, X = 400, Y = 300 };
        var edge = new DiagramEdge { SourceId = a.Id, TargetId = b.Id, Label = "appelle", Routing = EdgeRouting.Manhattan };
        var source = new DiagramDocument { Title = "Démo", Nodes = [a, b], Edges = [edge] };

        var result = new DotDiagramImporter().Import(new DotDiagramExporter().Export(source));
        var nodes = result.Document.Nodes;

        Assert.False(result.NeedsLayout);
        Assert.Equal(["Client \"VIP\"", "Serveur"], nodes.Select(node => node.Title));
        Assert.Equal(ColorEnum.Teal300, nodes[0].FillColor);
        Assert.Equal(DiagramShapeKind.Ellipse, nodes[1].Shape);
        // Positions relatives conservées (l’axe vertical DOT est inversé puis ramené au canevas).
        Assert.Equal(300, nodes[1].X - nodes[0].X, 3);
        Assert.Equal(220, nodes[1].Y - nodes[0].Y, 3);
        Assert.Equal(("appelle", EdgeRouting.Manhattan), (result.Document.Edges[0].Label, result.Document.Edges[0].Routing));
    }

    [Fact]
    public void SansPosition_PoseEnGrille()
    {
        var result = new DotDiagramImporter().Import("digraph { a -> b; c }");

        Assert.True(result.NeedsLayout);
        Assert.Equal(3, result.Document.Nodes.Select(node => (node.X, node.Y)).Distinct().Count());
    }

    [Fact]
    public void LibelleHtml_EtPorts()
    {
        var document = Import("digraph { a [label=<<b>Gras</b><br/>suite &amp; fin>]; a:p1 -> b:s:n }");

        Assert.Equal("Gras\nsuite & fin", document.Nodes[0].Title);
        Assert.Single(document.Edges);
    }

    [Theory]
    [InlineData("flowchart { }", "ligne 1 : « graph » ou « digraph » attendu au début du fichier (trouvé « flowchart »).")]
    [InlineData("digraph { a -> }", "ligne 1 : nœud attendu (trouvé « } »).")]
    [InlineData("digraph { a [label=\"x] }", "ligne 1 : chaîne non refermée.")]
    [InlineData("digraph { a", "« } » attendu (fin du fichier atteinte).")]
    [InlineData("digraph {\n a @ b }", "ligne 2 : caractère « @ » inattendu.")]
    public void FichierInvalide_MessageExact(string dot, string message) =>
        Assert.Equal(message, Assert.Throws<InvalidDataException>(() => new DotDiagramImporter().Import(dot)).Message);
}
