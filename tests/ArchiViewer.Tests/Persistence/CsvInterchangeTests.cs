using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Persistence.Import;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Persistence;

public sealed class CsvInterchangeTests
{
    private static readonly IDiagramSerializer Serializer = TestServices.Serializer;

    [Fact]
    public void AllerRetour_Demo_RedonneLeMemeDiagrammeSansImages()
    {
        var demo = Serializer.Deserialize(File.ReadAllText(TestServices.DemoPath));
        foreach (var node in demo.Nodes)
            node.ImageData = null;

        var result = new CsvDiagramImporter().Import(new CsvDiagramExporter().Export(demo));

        Assert.False(result.NeedsLayout);
        Assert.Equal(Serializer.Serialize(demo), Serializer.Serialize(result.Document));
    }

    [Fact]
    public void Export_PointVirguleBomEtColonneType()
    {
        var node = new DiagramNode { Title = "A; \"B\"", ImageData = [1] };
        var csv = new CsvDiagramExporter().Export(new DiagramDocument { Nodes = [node] });
        var lines = csv.Split("\r\n");

        Assert.StartsWith("﻿type;id;title;kind;", lines[0]);
        Assert.DoesNotContain("imageData", lines[0]);
        Assert.StartsWith("diagramme;;Diagramme sans titre;Drawing;", lines[1]);
        Assert.StartsWith($"forme;{node.Id};\"A; \"\"B\"\"\";", lines[2]);
    }

    [Fact]
    public void Import_TableauMinimal_VirgulesEtTitres()
    {
        const string csv = """
            Titre,Forme,Cible,Source,Libellé
            Web,Ellipse,,,
            ,,Base,Web,SQL
            ,,Cache,"Web",
            """;

        var result = new CsvDiagramImporter().Import(csv);
        var document = result.Document;

        Assert.True(result.NeedsLayout);
        Assert.Equal(["Web", "Base", "Cache"], document.Nodes.Select(node => node.Title));
        Assert.Equal(DiagramShapeKind.Ellipse, document.Nodes[0].Shape);
        Assert.Equal(2, document.Edges.Count);
        Assert.All(document.Edges, edge => Assert.Equal(document.Nodes[0].Id, edge.SourceId));
        Assert.Equal("SQL", document.Edges[0].Label);
        Assert.All(document.Nodes, node => Assert.True(node.X >= ImportPlacement.Margin));
    }

    [Fact]
    public void Import_IdentifiantsEtrangers_PositionsEtCouleurs()
    {
        const string csv = """
            type;id;title;x;y;fillColor;source;target
            forme;a;Client;10;20;Teal300;;
            forme;b;Serveur;200;20;;;
            lien;;;;;;a;b
            """;

        var result = new CsvDiagramImporter().Import(csv);

        Assert.False(result.NeedsLayout);
        Assert.Equal((10d, 20d), (result.Document.Nodes[0].X, result.Document.Nodes[0].Y));
        Assert.Equal(ColorEnum.Teal300, result.Document.Nodes[0].FillColor);
        Assert.Equal(result.Document.Nodes[1].Id, result.Document.Edges[0].TargetId);
    }

    [Theory]
    [InlineData("", "le fichier est vide.")]
    [InlineData("a;b\n1;2", "aucune colonne « title » (ou « Titre ») ni « source » : ce tableau ne décrit pas un diagramme.")]
    [InlineData("type;title\ncercle;A", "ligne 2 : type « cercle » inconnu (diagramme, forme ou lien).")]
    [InlineData("type;id;title\nforme;a;A\nforme;a;B", "ligne 3 : la forme « a » est déclarée deux fois.")]
    [InlineData("title;x\nA;douze", "ligne 2, colonne « x » : valeur « douze » illisible.")]
    [InlineData("type;title;source;target\nlien;;;B", "ligne 2 : le lien n’a pas de source ou de cible.")]
    [InlineData("title\n\"A", "un guillemet n’est pas refermé.")]
    public void Import_FichierInvalide_MessageExact(string csv, string message) =>
        Assert.Equal(message, Assert.Throws<InvalidDataException>(() => new CsvDiagramImporter().Import(csv)).Message);
}
