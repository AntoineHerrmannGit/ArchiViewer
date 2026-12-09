using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Persistence;

/// <summary>Note : format de fichier (version 2), migration de la version 1, export DOT.</summary>
public sealed class NotePersistenceTests
{
    private static IDiagramSerializer Serializer => TestServices.Serializer;

    [Fact]
    public void AllerRetour_ConserveTitreTexteEtSeparation()
    {
        var note = new DiagramNode { Shape = DiagramShapeKind.Note, Title = "Contexte", Body = "Ligne 1\nLigne 2", ShowBodySeparator = false };
        var json = Serializer.Serialize(new DiagramDocument { Nodes = [note] });

        Assert.Contains("\"Version\": 2", json);
        var read = Assert.Single(Serializer.Deserialize(json).Nodes);
        Assert.Equal((DiagramShapeKind.Note, "Contexte", "Ligne 1\nLigne 2", false), (read.Shape, read.Title, read.Body, read.ShowBodySeparator));
    }

    [Fact]
    public void AutreForme_ProprietesDeNoteNonEcrites_SaufTexteConserve()
    {
        var plain = new DiagramNode();
        var formerNote = new DiagramNode { Body = "ancien texte de note" };
        var json = Serializer.Serialize(new DiagramDocument { Nodes = [plain] });
        Assert.DoesNotContain("Body", json);
        Assert.DoesNotContain("ShowBodySeparator", json);

        json = Serializer.Serialize(new DiagramDocument { Nodes = [formerNote] });
        Assert.Contains("\"Body\": \"ancien texte de note\"", json);
        Assert.DoesNotContain("ShowBodySeparator", json);
        Assert.Equal("ancien texte de note", Serializer.Deserialize(json).Nodes[0].Body);
    }

    [Fact]
    public void Version1_EstConvertieEnVersion2()
    {
        var json = $$"""{ "Version": 1, "Title": "Ancien", "Nodes": [ { "Id": "{{Guid.NewGuid()}}", "Title": "A" } ], "Edges": [] }""";
        var document = Serializer.Deserialize(json);
        Assert.Equal(DiagramDocument.CurrentVersion, document.Version);
        Assert.Equal((string.Empty, true), (document.Nodes[0].Body, document.Nodes[0].ShowBodySeparator));
    }

    [Fact]
    public void Validation_TexteNullRefuse()
    {
        var document = new DiagramDocument { Nodes = [new DiagramNode { Body = null! }] };
        var error = Assert.Throws<InvalidDataException>(() => Serializer.Serialize(document));
        Assert.Equal(ArchiViewer.Persistence.Validation.DiagramValidator.InvalidNodeMessage, error.Message);
    }

    [Fact]
    public void Dot_NoteSepareeEnEnregistrement_SinonTitrePuisTexte()
    {
        var separated = new DiagramNode { Shape = DiagramShapeKind.Note, Title = "Titre {x}", Body = "a|b\nc" };
        var joined = new DiagramNode { Shape = DiagramShapeKind.Note, Title = "Titre", Body = "Texte", ShowBodySeparator = false };

        var dot = new DotDiagramExporter().Export(new DiagramDocument { Nodes = [separated, joined] });

        Assert.Contains("[label=\"{Titre \\{x\\}|a\\|b\\nc}\", shape=record", dot);
        Assert.Contains("[label=\"Titre\\n\\nTexte\", shape=box", dot);
    }
}
