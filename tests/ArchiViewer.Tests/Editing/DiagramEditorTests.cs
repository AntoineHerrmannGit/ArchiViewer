using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Editing.Layers;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Editing;

public sealed class DiagramEditorTests
{
    private readonly EditorFixture _fixture = new();

    private ArchiViewer.Editing.DiagramEditor Editor => _fixture.Editor;

    // ----- Formes -----

    [Theory]
    [InlineData(DiagramShapeKind.Rectangle, "Nouvelle forme")]
    [InlineData(DiagramShapeKind.Ellipse, "Étape")]
    [InlineData(DiagramShapeKind.Diamond, "Décision")]
    public void AddNode_TitreParDefautEtHauteur100(DiagramShapeKind shape, string title)
    {
        var node = Editor.AddNode(shape, new Point2D(1000, 500), new Size2D(1800, 1100));
        Assert.Equal(title, node.Title);
        Assert.Equal(100, node.Height);
        Assert.Equal((1000 - 90, 500 - 50), (node.X, node.Y));
        Assert.Equal(LineStyle.Solid, node.BorderStyle);
        Assert.True(Editor.IsDirty);
        Assert.True(Editor.CanUndo);
    }

    [Fact]
    public void AddNode_TexteMesureSansContour()
    {
        var node = Editor.AddNode(DiagramShapeKind.Text, new Point2D(1000, 500), new Size2D(1800, 1100));
        Assert.Equal("Texte", node.Title);
        Assert.Equal(Math.Ceiling(19d + 8), node.Height);
        Assert.Equal(("Texte", 172d), _fixture.Measurer.Calls[^1]);
        Assert.Equal(LineStyle.Transparent, node.BorderStyle);
        Assert.Equal(ColorEnum.Transparent, node.BorderColor);
    }

    [Fact]
    public void AddNode_EnCascadeEtDansLeCanevas()
    {
        var size = new Size2D(1800, 1100);
        Editor.AddNode(DiagramShapeKind.Rectangle, new Point2D(1000, 500), size);
        var second = Editor.AddNode(DiagramShapeKind.Rectangle, new Point2D(1000, 500), size);
        Assert.Equal(1000 - 90 + 35, second.X);

        var corner = Editor.AddNode(DiagramShapeKind.Rectangle, new Point2D(-500, 5000), size);
        Assert.Equal((0, 1000), (corner.X, corner.Y));
    }

    [Fact]
    public void AddNode_AuPremierPlan()
    {
        var a = _fixture.Node();
        _fixture.Load([a]);
        var node = Editor.AddNode(DiagramShapeKind.Ellipse, new Point2D(0, 0), new Size2D(1800, 1100));
        Assert.Equal(node.Id, Editor.GetLayerEntries()[^1].Id);
    }

    [Fact]
    public void TexteDevenantRectangle_RetrouveLaHauteur100_EtInversement()
    {
        var node = Editor.AddNode(DiagramShapeKind.Text, new Point2D(500, 500), new Size2D(1800, 1100));
        Editor.SetShape([node.Id], DiagramShapeKind.Rectangle);
        Assert.Equal(100, node.Height);

        Editor.SetShape([node.Id], DiagramShapeKind.Text);
        Assert.Equal(27, node.Height);
    }

    [Fact]
    public void TitreDUnTexte_RecalculeLaHauteur()
    {
        var node = Editor.AddNode(DiagramShapeKind.Text, new Point2D(500, 500), new Size2D(1800, 1100));
        Editor.SetNodeTitle(node.Id, "ligne 1\nligne 2\nligne 3");
        Assert.Equal(3 * 19 + 8, node.Height);
    }

    [Fact]
    public void ChargerUnDocument_MesureLesTextes()
    {
        var text = new DiagramNode { Shape = DiagramShapeKind.Text, Title = "a\nb", Height = 500 };
        _fixture.Load([text]);
        Assert.Equal(2 * 19 + 8, text.Height);
        Assert.False(Editor.IsDirty);
    }

    [Fact]
    public void Deplacement_ApercuSansHistoriquePuisCommit()
    {
        var (a, b) = (_fixture.Node(100, 100), _fixture.Node(500, 100));
        var edge = _fixture.Edge(a, b);
        _fixture.Load([a, b], [edge]);

        Editor.PreviewMoveNodes(new Dictionary<Guid, Point2D> { [a.Id] = new(100, 100) }, new Vector2D(-150, 30));
        Assert.Equal((0, 130), (a.X, a.Y));
        Assert.False(Editor.CanUndo);
        Assert.Contains(edge.Id, _fixture.Changes[^1].EdgeIds);

        Assert.True(Editor.Commit());
        Assert.True(Editor.CanUndo);
        Assert.False(Editor.Commit());
    }

    [Fact]
    public void TitreSurPlace_AnnuleSansEntreeDHistorique()
    {
        var a = _fixture.Node();
        _fixture.Load([a]);
        var original = a.Title;
        Editor.PreviewNodeTitle(a.Id, "brouillon");
        Editor.PreviewNodeTitle(a.Id, original);
        Assert.False(Editor.Commit());
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void SaisieDuTitre_UneSeuleEntreeDHistorique()
    {
        var a = _fixture.Node();
        _fixture.Load([a]);
        foreach (var text in new[] { "A", "AB", "ABC" })
            Editor.SetNodeTitle(a.Id, text, coalesceTextInput: true);
        Editor.EndTextInputCoalescing();

        Assert.True(Editor.Undo());
        Assert.Equal("Nouvelle forme", Editor.Document.Nodes[0].Title);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void Proprietes_AppliqueesAPlusieursFormes()
    {
        var (a, b) = (_fixture.Node(), _fixture.Node());
        _fixture.Load([a, b]);
        Editor.SetFillColor([a.Id, b.Id], ColorEnum.Red300);
        Editor.SetBorderThickness([a.Id], 0);
        Editor.SetTextColor([b.Id], ColorEnum.Teal500);
        Editor.SetTextColor([b.Id], null);

        Assert.All(new[] { a, b }, node => Assert.Equal(ColorEnum.Red300, node.FillColor));
        Assert.Equal(1, a.BorderThickness);
        Assert.Null(b.TextColor);
        Assert.Throws<ArgumentException>(() => Editor.SetTextColor([a.Id], ColorEnum.Transparent));
    }

    [Fact]
    public void Image_IntegreeEtRetiree()
    {
        var a = _fixture.Node();
        _fixture.Load([a]);
        Editor.SetImage(a.Id, [1, 2, 3]);
        Assert.True(a.HasImage);
        Editor.SetImage(a.Id, null);
        Assert.Null(a.ImageData);
    }

    // ----- Groupes et suppression -----

    [Fact]
    public void GrouperPuisDegrouper()
    {
        var (a, b, c) = (_fixture.Node(), _fixture.Node(), _fixture.Node());
        _fixture.Load([a, b, c]);
        Assert.Null(Editor.Group([a.Id]));

        var group = Editor.Group([a.Id, b.Id])!.Value;
        Assert.Equal([a.Id, b.Id], Editor.GetGroupMembers(b.Id).Select(node => node.Id));
        Assert.Equal([c.Id], Editor.GetGroupMembers(c.Id).Select(node => node.Id));

        Assert.True(Editor.Ungroup([a.Id]));
        Assert.Null(b.GroupId);
        Assert.False(Editor.Ungroup([c.Id]));
        _ = group;
    }

    [Fact]
    public void SupprimerUneForme_SupprimeSesLiensSortantsEtLaRetireDesCibles()
    {
        var (a, b, c, d) = (_fixture.Node(), _fixture.Node(), _fixture.Node(), _fixture.Node());
        var fromB = _fixture.Edge(b, c);
        var multi = _fixture.Edge(a, b, c);
        var onlyB = _fixture.Edge(d, b);
        var kept = _fixture.Edge(c, d);
        _fixture.Load([a, b, c, d], [fromB, multi, onlyB, kept]);

        Assert.True(Editor.DeleteNodes([b.Id]));

        Assert.Equal([multi.Id, kept.Id], Editor.Document.Edges.Select(edge => edge.Id));
        Assert.Equal([c.Id], multi.GetTargetIds());
        Assert.Null(multi.AdditionalTargetIds);
        Assert.False(Editor.Index.ContainsNode(b.Id));
        Assert.Contains(b.Id, _fixture.Changes[^1].NodeIds);
        Assert.Contains(fromB.Id, _fixture.Changes[^1].EdgeIds);
    }

    [Fact]
    public void SupprimerUnMembre_DissoutUnGroupeReduitAUneForme()
    {
        var group = Guid.NewGuid();
        var (a, b) = (_fixture.Node(group: group), _fixture.Node(group: group));
        _fixture.Load([a, b]);
        Editor.DeleteNodes([a.Id]);
        Assert.Null(b.GroupId);
    }

    [Fact]
    public void SupprimerPuisAnnuler_RestaureTout()
    {
        var (a, b) = (_fixture.Node(), _fixture.Node());
        var edge = _fixture.Edge(a, b);
        _fixture.Load([a, b], [edge]);
        Editor.DeleteNodes([a.Id]);

        Assert.True(Editor.Undo());
        Assert.Equal(2, Editor.Document.Nodes.Count);
        Assert.Single(Editor.Document.Edges);
        Assert.True(Editor.Index.ContainsEdge(edge.Id));
        Assert.True(_fixture.Changes[^1].DocumentReplaced);
        Assert.False(Editor.IsDirty);

        Assert.True(Editor.Redo());
        Assert.Single(Editor.Document.Nodes);
    }

    // ----- Liens -----

    [Fact]
    public void AddEdge_RefuseUneFormeVersElleMeme()
    {
        var (a, b) = (_fixture.Node(), _fixture.Node());
        _fixture.Load([a, b]);
        Assert.Null(Editor.AddEdge(a.Id, a.Id, EdgeDirection.Forward, EdgeRouting.Straight));
        Assert.Null(Editor.AddEdge(a.Id, Guid.NewGuid(), EdgeDirection.Forward, EdgeRouting.Straight));

        var edge = Editor.AddEdge(a.Id, b.Id, EdgeDirection.Both, EdgeRouting.Spline)!;
        Assert.Equal((EdgeDirection.Both, EdgeRouting.Spline), (edge.Direction, edge.Routing));
        Assert.Contains(edge, Editor.Index.GetAdjacentEdges(b.Id));
    }

    [Fact]
    public void SetEdgeEndpoints_RefuseLaSourceParmiLesCibles()
    {
        var (a, b, c) = (_fixture.Node(), _fixture.Node(), _fixture.Node());
        var edge = _fixture.Edge(a, b);
        _fixture.Load([a, b, c], [edge]);

        Assert.False(Editor.SetEdgeEndpoints(edge.Id, b.Id, [b.Id]));
        Assert.True(Editor.SetEdgeEndpoints(edge.Id, c.Id, [a.Id, b.Id]));
        Assert.Equal(c.Id, edge.SourceId);
        Assert.Contains(edge, Editor.Index.GetAdjacentEdges(c.Id));
    }

    [Fact]
    public void NombreDeCoudes_ChangerEffaceLePointMilieu()
    {
        var (a, b) = (_fixture.Node(), _fixture.Node(500));
        var edge = _fixture.Edge(a, b);
        edge.ManhattanPointOffsetX = 0;
        edge.ManhattanPointOffsetY = 12;
        _fixture.Load([a, b], [edge]);

        Editor.SetManhattanBendCount(edge.Id, 1);
        Assert.Equal(12, edge.ManhattanPointOffsetY);
        Editor.SetManhattanBendCount(edge.Id, 2);
        Assert.Null(edge.ManhattanPointOffsetY);
        Assert.Throws<ArgumentOutOfRangeException>(() => Editor.SetManhattanBendCount(edge.Id, 3));
    }

    [Fact]
    public void PoigneeManhattan_PasseADeuxCoudesPuisReinitialisation()
    {
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(500, 200));
        var edge = _fixture.Edge(a, b);
        edge.Routing = EdgeRouting.Manhattan;
        _fixture.Load([a, b], [edge]);

        Editor.PreviewEditHandleDrag(edge.Id, new Point2D(300, 300));
        Assert.Equal(2, edge.ManhattanBendCount);
        Assert.True(Editor.Commit());

        Editor.ResetManhattan(edge.Id);
        Assert.Equal(1, edge.ManhattanBendCount);
        Assert.Null(edge.ManhattanPointOffsetX);
    }

    [Fact]
    public void PoigneeSpline_FixeLePointMilieuPuisReinitialisation()
    {
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(500, 0));
        var edge = _fixture.Edge(a, b);
        edge.Routing = EdgeRouting.Spline;
        _fixture.Load([a, b], [edge]);

        Editor.PreviewEditHandleDrag(edge.Id, new Point2D(340, 150));
        Assert.NotNull(edge.SplinePointOffsetX);
        Editor.ResetSpline(edge.Id);
        Assert.Null(edge.SplinePointOffsetX);
    }

    [Fact]
    public void Libelle_DeplacementBorne()
    {
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(500, 0));
        var edge = _fixture.Edge(a, b);
        edge.Label = "appelle";
        _fixture.Load([a, b], [edge]);

        Editor.PreviewEdgeLabelDrag(edge.Id, 0, 0, new Vector2D(500, -10));
        Assert.Equal(48, edge.LabelOffsetAlong);
        Assert.Equal(-10, edge.LabelOffsetPerpendicular);
        Assert.True(Editor.Commit());
    }

    [Fact]
    public void Fusion_RegroupeLesLiensCompatiblesEnUnLienMultiCibles()
    {
        var (a, b, c, d, e) = (_fixture.Node(), _fixture.Node(300), _fixture.Node(300, 300), _fixture.Node(600), _fixture.Node(900));
        var first = _fixture.Edge(a, b);
        first.SplinePointOffsetX = first.SplinePointOffsetY = 4;
        var second = _fixture.Edge(a, c, b);
        var other = _fixture.Edge(a, d);
        other.Label = "différent";
        var otherSource = _fixture.Edge(e, d);
        _fixture.Load([a, b, c, d, e], [first, second, other, otherSource]);

        Assert.Equal([first.Id, second.Id], Editor.GetMergeableOutgoingEdges(first.Id).Select(edge => edge.Id));
        Assert.Equal(2, Editor.GetMergedTargetCount(first.Id));
        Assert.True(Editor.MergeOutgoingEdges(first.Id));

        Assert.Equal([b.Id, c.Id], first.GetTargetIds());
        Assert.Null(first.SplinePointOffsetX);
        Assert.DoesNotContain(second, Editor.Document.Edges);
        Assert.False(Editor.MergeOutgoingEdges(other.Id));
    }

    [Fact]
    public void Fusion_ExclutLesLiensVersLeurSource()
    {
        var (a, b) = (_fixture.Node(), _fixture.Node());
        var loop = new DiagramEdge { SourceId = a.Id, TargetId = a.Id };
        var normal = _fixture.Edge(a, b);
        _fixture.Load([a, b], [loop, normal]);
        Assert.Empty(Editor.GetMergeableOutgoingEdges(loop.Id));
        Assert.Single(Editor.GetMergeableOutgoingEdges(normal.Id));
    }

    // ----- Plans, mise en page, canevas -----

    [Fact]
    public void Plans_RenumerotesALOuvertureEtApresAnnulation()
    {
        var (a, b) = (new DiagramNode { LayerOrder = 40 }, new DiagramNode { LayerOrder = 7 });
        _fixture.Load([a, b]);
        Assert.Equal((1, 0), (a.LayerOrder, b.LayerOrder));

        Assert.True(Editor.MoveToFront([LayerEntry.Node(b.Id)]));
        Assert.Equal(b.Id, Editor.GetLayerEntries()[^1].Id);
        Assert.False(Editor.MoveToFront([LayerEntry.Node(b.Id)]));
        Assert.True(_fixture.Changes[^1].LayersChanged);

        Editor.Undo();
        Assert.Equal([1, 0], Editor.Document.Nodes.Select(node => node.LayerOrder));
    }

    [Fact]
    public void Positions_AppliqueesEtTracesReinitialises()
    {
        var (a, b) = (_fixture.Node(), _fixture.Node());
        var edge = _fixture.Edge(a, b);
        edge.ManhattanPointOffsetX = edge.ManhattanPointOffsetY = 3;
        _fixture.Load([a, b], [edge]);

        Assert.True(Editor.ApplyNodePositions(new Dictionary<Guid, Point2D> { [a.Id] = new(10, 20) }));
        Assert.Equal((10, 20), (a.X, a.Y));
        Assert.Null(edge.ManhattanPointOffsetX);
        Editor.Undo();
        Assert.Equal(100, Editor.Document.Nodes[0].X);
    }

    [Fact]
    public void TranslateAll_SansEntreeEtAnnulerNeFaitPasSauterLeDiagramme()
    {
        var a = _fixture.Node(100, 100);
        _fixture.Load([a]);
        Editor.SetFillColor([a.Id], ColorEnum.Red300);

        Editor.TranslateAll(1800, 0);
        Assert.Equal(1900, a.X);
        Assert.False(Editor.Commit());

        Editor.Undo();
        Assert.Equal(1900, Editor.Document.Nodes[0].X);
        Assert.False(Editor.IsDirty);
    }

    [Fact]
    public void RemeasureTextNodes_SansEntreeDHistorique()
    {
        var text = new DiagramNode { Shape = DiagramShapeKind.Text, Title = "abc" };
        _fixture.Load([text]);
        _fixture.Measurer.Calls.Clear();
        Editor.RemeasureTextNodes();
        Assert.Single(_fixture.Measurer.Calls);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void Enregistrement_TitreDuFichierPourUnDocumentSansTitre()
    {
        var previous = Editor.PrepareTitleForSave("Plan");
        Assert.Equal(DiagramDocument.UntitledTitle, previous);
        Assert.Equal("Plan", Editor.Document.Title);
        Editor.MarkSaved();
        Assert.False(Editor.IsDirty);

        Editor.PrepareTitleForSave("Autre");
        Assert.Equal("Plan", Editor.Document.Title);
    }

    [Fact]
    public void HistoryChanged_SignaleLesChangementsDEtat()
    {
        var a = _fixture.Node();
        _fixture.Load([a]);
        Editor.SetFillColor([a.Id], ColorEnum.Red300);
        Assert.True(_fixture.HistoryChanges > 0);
    }
}
