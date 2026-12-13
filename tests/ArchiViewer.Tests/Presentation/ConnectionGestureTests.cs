using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Tests.Support;
using static ArchiViewer.Tests.Support.PresentationFixture;

namespace ArchiViewer.Tests.Presentation;

/// <summary>
/// Création des liens et rattachement des extrémités à la souris : points d’attache proposés, aimantés, fixés.
/// Formes de 180 × 100 : A en (100, 100) a son milieu droit en (283, 150) ; B en (500, 100), son milieu gauche en
/// (497, 150) ; C en (500, 400), son premier point en haut à droite du milieu en (622, 397).
/// </summary>
public sealed class ConnectionGestureTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();
    private readonly DiagramNode _a = Node(100, 100, title: "A");
    private readonly DiagramNode _b = Node(500, 100, title: "B");
    private readonly DiagramNode _c = Node(500, 400, title: "C");

    private DiagramViewModel Diagram => _fixture.Diagram;

    public void Dispose() => _fixture.Dispose();

    [Fact]
    public void Survol_EnModeLiaison_ProposeLesPointsEtAimanteLePlusProche()
    {
        _fixture.Load([_a, _b]);
        Diagram.PointerHover(new Point2D(286, 154));
        Assert.Null(Diagram.AnchorHints);

        Diagram.StartConnection();
        Diagram.PointerHover(new Point2D(286, 154));
        var hints = Assert.IsType<AnchorHints>(Diagram.AnchorHints);
        Assert.Equal(EdgeAnchorGeometry.All(_a).Count, hints.Points.Count);
        AssertNear(new Point2D(283, 150), hints.Highlight!.Value);

        Diagram.PointerHover(new Point2D(190, 150));
        Assert.Null(Diagram.AnchorHints!.Highlight);
        Diagram.PointerHover(new Point2D(400, 400));
        Assert.Null(Diagram.AnchorHints);
    }

    [Fact]
    public void Glisser_DUnPointDAttacheAUnAutre_CreeLeLienFixe()
    {
        _fixture.Load([_a, _b]);
        Diagram.StartConnection();

        Assert.True(Diagram.PointerDownOnNode(_a.Id, new Point2D(281, 152), false, 1));
        Diagram.PointerMove(new Point2D(493, 147));
        var preview = Assert.IsType<LinePreview>(Diagram.LinePreview);
        AssertNear(new Point2D(283, 150), preview.From);
        AssertNear(new Point2D(497, 150), preview.To);
        Diagram.PointerUp(new Point2D(493, 147));

        var edge = Assert.Single(Diagram.Editor.Document.Edges);
        Assert.Equal((new EdgeAnchor(NodeSide.Right, 0), new EdgeAnchor(NodeSide.Left, 0)), (edge.SourceAnchor, edge.TargetAnchor));
        Assert.Equal("Lien créé", _fixture.Status);
        Assert.Null(Diagram.LinePreview);
        Assert.False(Diagram.IsConnectionMode);
    }

    [Fact]
    public void Glisser_AuMilieuDesFormes_ExtremitesAutomatiques()
    {
        _fixture.Load([_a, _b]);
        Diagram.StartConnection();
        Diagram.PointerDownOnNode(_a.Id, new Point2D(190, 150), false, 1);
        Diagram.PointerMove(new Point2D(590, 150));
        Diagram.PointerUp(new Point2D(590, 150));

        Assert.False(Assert.Single(Diagram.Editor.Document.Edges).HasAnchors);
    }

    [Fact]
    public void Glisser_VersLeFond_Annule()
    {
        _fixture.Load([_a, _b]);
        Diagram.StartConnection();
        Diagram.PointerDownOnNode(_a.Id, new Point2D(190, 150), false, 1);
        Diagram.PointerMove(new Point2D(300, 500));
        Diagram.PointerUp(new Point2D(300, 500));

        Assert.Empty(Diagram.Editor.Document.Edges);
        Assert.Equal("Création du lien annulée", _fixture.Status);
        Assert.Null(Diagram.LinePreview);
    }

    [Fact]
    public void ClicPuisClic_GardeLesPointsDAttache()
    {
        _fixture.Load([_a, _b]);
        Diagram.StartConnection();
        Diagram.PointerDownOnNode(_a.Id, new Point2D(283, 150), false, 1);
        Diagram.PointerUp(new Point2D(283, 150));
        Assert.Equal("Source : A. Cliquez sur une forme cible.", _fixture.Status);

        Diagram.PointerHover(new Point2D(495, 151));
        AssertNear(new Point2D(497, 150), Diagram.LinePreview!.Value.To);
        // Un point d’attache déborde un peu de la forme : le clic juste à côté la vise encore.
        Assert.False(Diagram.PointerDownOnCanvas(new Point2D(495, 151)));

        var edge = Assert.Single(Diagram.Editor.Document.Edges);
        Assert.Equal((new EdgeAnchor(NodeSide.Right, 0), new EdgeAnchor(NodeSide.Left, 0)), (edge.SourceAnchor, edge.TargetAnchor));
    }

    [Fact]
    public void PoigneeDExtremite_RattacheAuPointDUneAutreForme_PuisAnnuler()
    {
        var edge = Edge(_a, _b);
        _fixture.Load([_a, _b, _c], [edge]);
        Diagram.SelectEdge(edge.Id);
        Assert.True(Diagram.TryGetEdgeItem(edge.Id, out var item));
        Assert.Equal(2, item.EndHandles.Count);

        var target = item.EndHandles.Single(handle => !handle.IsSource).Position;
        Assert.True(Diagram.PointerDownOnEdgeEnd(edge.Id, isSource: false, target));
        Diagram.PointerMove(new Point2D(620, 395));
        Assert.NotNull(Diagram.AnchorHints);
        Diagram.PointerUp(new Point2D(620, 395));

        var changed = Diagram.Editor.Document.Edges[0];
        Assert.Equal((_c.Id, new EdgeAnchor(NodeSide.Top, 1)), (changed.TargetId, changed.TargetAnchor));
        Assert.Equal("Extrémité du lien fixée au point d’attache", _fixture.Status);
        Assert.Null(Diagram.LinePreview);

        Diagram.Editor.Undo();
        Assert.Equal((_b.Id, (EdgeAnchor?)null), (Diagram.Editor.Document.Edges[0].TargetId, Diagram.Editor.Document.Edges[0].TargetAnchor));
    }

    [Fact]
    public void PoigneeDExtremite_SurLAutreForme_OuSurLeFond_Refusee()
    {
        var edge = Edge(_a, _b);
        _fixture.Load([_a, _b], [edge]);
        Diagram.SelectEdge(edge.Id);

        Diagram.PointerDownOnEdgeEnd(edge.Id, isSource: true, new Point2D(283, 150));
        Diagram.PointerMove(new Point2D(590, 150));
        Diagram.PointerUp(new Point2D(590, 150));
        Assert.Equal("Un lien ne peut pas relier une forme à elle-même", _fixture.Status);

        Diagram.PointerDownOnEdgeEnd(edge.Id, isSource: true, new Point2D(283, 150));
        Diagram.PointerMove(new Point2D(300, 500));
        Diagram.PointerUp(new Point2D(300, 500));
        Assert.Equal("Extrémité du lien inchangée : relâchez-la sur une forme", _fixture.Status);
        Assert.Equal(_a.Id, Diagram.Editor.Document.Edges[0].SourceId);
    }

    private static void AssertNear(Point2D expected, Point2D actual)
    {
        Assert.Equal(expected.X, actual.X, 1);
        Assert.Equal(expected.Y, actual.Y, 1);
    }
}
