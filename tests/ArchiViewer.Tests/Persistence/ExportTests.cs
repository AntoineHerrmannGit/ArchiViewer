using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Files;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Persistence;

public sealed class ExportTests
{
    [Fact]
    public void Catalogue_ContientJsonDotGraphMlPuisCsv()
    {
        var catalog = TestServices.CreatePersistence().GetRequiredService<IDiagramExporterCatalog>();
        Assert.Equal(["json", "dot", "graphml", "csv"], catalog.Exporters.Select(exporter => exporter.Id));
        Assert.Equal(".dot", catalog.Get("DOT").DefaultExtension);
        Assert.Throws<KeyNotFoundException>(() => catalog.Get("svg"));
    }

    [Fact]
    public void Catalogue_RefuseDeuxExportateursDeMemeIdentifiant() =>
        Assert.Throws<ArgumentException>(() => new DiagramExporterCatalog([new DotDiagramExporter(), new DotDiagramExporter()]));

    [Fact]
    public void Dot_DecritFormesEtLiens()
    {
        var a = new DiagramNode { Title = "Client \"VIP\"\nweb", X = 96, Y = 40 };
        var b = new DiagramNode { Shape = DiagramShapeKind.Diamond };
        var edge = new DiagramEdge { SourceId = a.Id, TargetId = b.Id, Label = "appelle", Direction = EdgeDirection.Both };
        var dot = new DotDiagramExporter().Export(new DiagramDocument { Nodes = [a, b], Edges = [edge] });

        Assert.StartsWith("digraph ArchiViewer {", dot);
        Assert.Contains("label=\"Client \\\"VIP\\\"\\nweb\"", dot);
        // Centre de la forme, en points (¾ de pixel), axe vertical vers le haut.
        Assert.Contains(FormattableString.Invariant($"pos=\"{(96 + a.Width / 2) * 0.75:0.##},-{(40 + a.Height / 2) * 0.75:0.##}!\""), dot);
        Assert.Contains("shape=diamond", dot);
        Assert.Contains($"\"{a.Id}\" -> \"{b.Id}\" [dir=both", dot);
        Assert.Contains("label=\"appelle\"", dot);
    }

    [Fact]
    public void ServiceDeFichiers_EnregistrePuisRelit()
    {
        using var directory = new TemporaryDirectory();
        var files = TestServices.CreatePersistence().GetRequiredService<IDiagramFileService>();
        var document = new DiagramDocument { Title = "Essai", Nodes = [new DiagramNode()] };
        var path = directory.File("essai.json");

        files.Save(path, document);
        Assert.Equal("Essai", files.Load(path).Title);
        Assert.Single(Directory.GetFiles(directory.Path));
    }

    [Fact]
    public void ServiceDeFichiers_DocumentInvalide_NeTouchePasAuFichier()
    {
        using var directory = new TemporaryDirectory();
        var files = TestServices.CreatePersistence().GetRequiredService<IDiagramFileService>();
        var path = directory.File("essai.json");
        File.WriteAllText(path, "contenu précédent");

        Assert.Throws<InvalidDataException>(() => files.Save(path, new DiagramDocument { Title = " " }));
        Assert.Equal("contenu précédent", File.ReadAllText(path));
    }
}
