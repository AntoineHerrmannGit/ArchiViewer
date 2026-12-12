using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Persistence.Validation;

namespace ArchiViewer.Tests.Persistence;

public sealed class DiagramValidatorTests
{
    private static readonly DiagramValidator Validator = new();

    private static (DiagramDocument Document, DiagramNode A, DiagramNode B, DiagramNode C, DiagramEdge Edge) Valid()
    {
        var (a, b, c) = (new DiagramNode(), new DiagramNode(), new DiagramNode());
        var edge = new DiagramEdge { SourceId = a.Id, TargetId = b.Id };
        return (new DiagramDocument { Nodes = [a, b, c], Edges = [edge] }, a, b, c, edge);
    }

    [Fact]
    public void DocumentValide_EstAccepte() => Validator.Validate(Valid().Document);

    [Fact]
    public void IconeAvecLogo_EstAcceptee()
    {
        var (document, a, b, _, _) = Valid();
        a.Shape = DiagramShapeKind.Icon;
        a.Icon = "M4 4h16v6H4z";
        b.Icon = "M0 0L24 24"; // Logo conservé par une forme qui n’est plus une icône.
        Validator.Validate(document);
    }

    [Fact]
    public void LienSimpleVersSaSource_EstAccepteCommeDansLAncienFormat()
    {
        var (document, a, _, _, edge) = Valid();
        edge.TargetId = a.Id;
        Validator.Validate(document);
    }

    public static TheoryData<string, Action<DiagramDocument, DiagramNode, DiagramNode, DiagramNode, DiagramEdge>> InvalidCases() => new()
    {
        { "titre vide", (d, _, _, _, _) => d.Title = "" },
        { "identifiant vide", (_, a, _, _, _) => a.Id = Guid.Empty },
        { "identifiant en double", (_, a, b, _, e) => { b.Id = a.Id; e.TargetId = a.Id; } },
        { "titre null", (_, a, _, _, _) => a.Title = null! },
        { "forme inconnue", (_, a, _, _, _) => a.Shape = (DiagramShapeKind)42 },
        { "texte transparent", (_, a, _, _, _) => a.TextColor = ColorEnum.Transparent },
        { "texte inconnu", (_, a, _, _, _) => a.TextColor = (ColorEnum)999 },
        { "remplissage inconnu", (_, a, _, _, _) => a.Filling = (FillingStyle)9 },
        { "X négatif", (_, a, _, _, _) => a.X = -1 },
        { "Y infini", (_, a, _, _, _) => a.Y = double.PositiveInfinity },
        { "largeur nulle", (_, a, _, _, _) => a.Width = 0 },
        { "hauteur NaN", (_, a, _, _, _) => a.Height = double.NaN },
        { "plan négatif", (_, a, _, _, _) => a.LayerOrder = -1 },
        { "plan trop grand", (_, a, _, _, _) => a.LayerOrder = int.MaxValue / 2 + 1 },
        { "épaisseur nulle", (_, a, _, _, _) => a.BorderThickness = 0 },
        { "icône sans logo", (_, a, _, _, _) => a.Shape = DiagramShapeKind.Icon },
        { "logo invalide", (_, a, _, _, _) => a.Icon = "L0 0" },
        { "groupe d’une forme", (_, a, _, _, _) => a.GroupId = Guid.NewGuid() },
        { "groupe vide", (_, a, b, _, _) => a.GroupId = b.GroupId = Guid.Empty },
        { "lien en double", (d, _, _, _, e) => d.Edges.Add(e.Clone()) },
        { "source inconnue", (_, _, _, _, e) => e.SourceId = Guid.NewGuid() },
        { "cible inconnue", (_, _, _, _, e) => e.TargetId = Guid.NewGuid() },
        { "sens inconnu", (_, _, _, _, e) => e.Direction = (EdgeDirection)9 },
        { "tracé inconnu", (_, _, _, _, e) => e.Routing = (EdgeRouting)9 },
        { "style inconnu", (_, _, _, _, e) => e.StrokeStyle = (LineStyle)9 },
        { "point sur un lien droit", (_, _, _, _, e) => e.Waypoints = [new DiagramPoint(1, 1)] },
        { "point infini", (_, _, _, _, e) => { e.Routing = EdgeRouting.Spline; e.Waypoints = [new DiagramPoint(double.NaN, 0)]; } },
        { "point négatif", (_, _, _, _, e) => { e.Routing = EdgeRouting.Spline; e.Waypoints = [new DiagramPoint(-1, 0)]; } },
        { "côté d’attache inconnu", (_, _, _, _, e) => e.SourceAnchor = new EdgeAnchor((NodeSide)7, 0) },
        { "rang d’attache démesuré", (_, _, _, _, e) => e.TargetAnchor = new EdgeAnchor(NodeSide.Top, EdgeAnchor.MaximumSlot + 1) },
        { "cinq points", (_, _, _, _, e) => { e.Routing = EdgeRouting.Spline; e.Waypoints = [new(1, 1), new(2, 2), new(3, 3), new(4, 4), new(5, 5)]; } },
        { "Manhattan en biais", (_, _, _, _, e) => { e.Routing = EdgeRouting.Manhattan; e.Waypoints = [new(1, 1), new(2, 2)]; } },
        { "libellé trop loin", (_, _, _, _, e) => e.LabelOffsetAlong = 48.5 },
        { "libellé trop écarté", (_, _, _, _, e) => e.LabelOffsetPerpendicular = -24.1 },
    };

    [Theory]
    [MemberData(nameof(InvalidCases))]
    public void DocumentInvalide_EstRefuse(string cas, Action<DiagramDocument, DiagramNode, DiagramNode, DiagramNode, DiagramEdge> corrupt)
    {
        var (document, a, b, c, edge) = Valid();
        corrupt(document, a, b, c, edge);
        var exception = Assert.Throws<InvalidDataException>(() => Validator.Validate(document));
        Assert.False(string.IsNullOrEmpty(exception.Message), cas);
    }

    [Fact]
    public void LibelleALaLimite_EstAccepte()
    {
        var (document, _, _, _, edge) = Valid();
        edge.LabelOffsetAlong = -48;
        edge.LabelOffsetPerpendicular = 24;
        Validator.Validate(document);
    }
}
