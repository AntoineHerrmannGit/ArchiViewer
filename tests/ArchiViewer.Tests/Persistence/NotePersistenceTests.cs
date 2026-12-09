using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Export;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Persistence;

/// <summary>Note : format de fichier, export DOT.</summary>
public sealed class NotePersistenceTests
{
    private static IDiagramSerializer Serializer => TestServices.Serializer;

    [Fact]
    public void AllerRetour_ConserveTitreTexteEtSeparation()
    {
        var note = new DiagramNode { Shape = DiagramShapeKind.Note, Title = "Contexte", Body = "Ligne 1\nLigne 2", ShowBodySeparator = false };
        var json = Serializer.Serialize(new DiagramDocument { Nodes = [note] });

        Assert.DoesNotContain("Version", json);
        var read = Assert.Single(Serializer.Deserialize(json).Nodes);
        Assert.Equal((DiagramShapeKind.Note, "Contexte", "Ligne 1\nLigne 2", false), (read.Shape, read.Title, read.Body, read.ShowBodySeparator));
    }

    [Fact]
    public void AutreForme_ProprietesDeNoteEcritesCommePourToutesLesFormes()
    {
        var formerNote = new DiagramNode { Body = "ancien texte de note" };
        var json = Serializer.Serialize(new DiagramDocument { Nodes = [formerNote] });
        Assert.Contains("\"Body\": \"ancien texte de note\"", json);
        Assert.Contains("\"ShowBodySeparator\": true", json);
        Assert.Equal("ancien texte de note", Serializer.Deserialize(json).Nodes[0].Body);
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
