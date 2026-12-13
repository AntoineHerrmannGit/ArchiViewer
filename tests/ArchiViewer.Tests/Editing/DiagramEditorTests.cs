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
    public void SupprimerUneForme_SupprimeSesLiensEntrantsEtSortants()
    {
        var (a, b, c, d) = (_fixture.Node(), _fixture.Node(), _fixture.Node(), _fixture.Node());
        var fromB = _fixture.Edge(b, c);
        var toB = _fixture.Edge(a, b);
        var onlyB = _fixture.Edge(d, b);
        var kept = _fixture.Edge(c, d);
        _fixture.Load([a, b, c, d], [fromB, toB, onlyB, kept]);

        Assert.True(Editor.DeleteNodes([b.Id]));

        Assert.Equal([kept.Id], Editor.Document.Edges.Select(edge => edge.Id));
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
    public void ExtremiteRattachee_AutreFormeEtPointDAttache_UneEntreeDHistorique()
    {
        var (a, b, c) = (_fixture.Node(100, 100), _fixture.Node(500, 100), _fixture.Node(500, 400));
        var edge = _fixture.Edge(a, b);
        edge.Routing = EdgeRouting.Spline;
        edge.Waypoints = [new DiagramPoint(400, 300)];
        _fixture.Load([a, b, c], [edge]);

        Assert.True(Editor.SetEdgeEnd(edge.Id, isSource: false, c.Id, new EdgeAnchor(NodeSide.Top, 9)));
        Assert.Equal(c.Id, edge.TargetId);
        // Rang ramené sur le côté (180 px de large : 2 rangs), points de passage effacés.
        Assert.Equal(new EdgeAnchor(NodeSide.Top, 2), edge.TargetAnchor);
        Assert.Empty(edge.Waypoints);
        Assert.Contains(edge, Editor.Index.GetAdjacentEdges(c.Id));

        Assert.True(Editor.Undo());
        var restored = Editor.Document.Edges[0];
        Assert.Equal((b.Id, (EdgeAnchor?)null, 1), (restored.TargetId, restored.TargetAnchor, restored.Waypoints.Count));
    }

    [Fact]
    public void ExtremiteRattachee_SurLaFormeDeLAutreBout_Refusee()
    {
        var (a, b) = (_fixture.Node(100, 100), _fixture.Node(500, 100));
        var edge = _fixture.Edge(a, b);
        _fixture.Load([a, b], [edge]);
        Assert.False(Editor.SetEdgeEnd(edge.Id, isSource: true, b.Id, null));
        Assert.Equal(a.Id, edge.SourceId);
    }

    [Fact]
    public void PointsDAttache_EffacesParReinitialiserEtParLaMiseEnPage_GardesAilleurs()
    {
        var (a, b, c) = (_fixture.Node(100, 100), _fixture.Node(500, 100), _fixture.Node(500, 400));
        var edge = _fixture.Edge(a, b);
        edge.SourceAnchor = new EdgeAnchor(NodeSide.Right, 0);
        edge.TargetAnchor = new EdgeAnchor(NodeSide.Left, 1);
        _fixture.Load([a, b, c], [edge]);

        // Changer la cible n’efface que le point d’attache de la cible.
        Assert.True(Editor.SetEdgeEndpoints(edge.Id, a.Id, c.Id));
        Assert.Equal((new EdgeAnchor(NodeSide.Right, 0), (EdgeAnchor?)null), (edge.SourceAnchor, edge.TargetAnchor));

        Editor.ResetEdgeRoute(edge.Id);
        Assert.False(edge.HasAnchors);
        Editor.Undo();
        Assert.True(Editor.Document.Edges[0].HasAnchors);

        Editor.ApplyLayout(new Dictionary<Guid, Point2D> { [a.Id] = new(0, 0) }, null);
        Assert.False(Editor.Document.Edges[0].HasAnchors);
    }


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
    public void SetEdgeEndpoints_RefuseUnLienDUneFormeVersElleMeme()
    {
        var (a, b, c) = (_fixture.Node(), _fixture.Node(), _fixture.Node());
        var edge = _fixture.Edge(a, b);
        _fixture.Load([a, b, c], [edge]);

        Assert.False(Editor.SetEdgeEndpoints(edge.Id, b.Id, b.Id));
        Assert.True(Editor.SetEdgeEndpoints(edge.Id, c.Id, b.Id));
        Assert.Equal(c.Id, edge.SourceId);
        Assert.Contains(edge, Editor.Index.GetAdjacentEdges(c.Id));
    }

    [Fact]
    public void PoigneeManhattan_DeplaceUnSegmentSansAjouterDePoint_PuisReinitialisation()
    {
        // Cible plus bas : coins en (90, 200) et (590, 200), sous les centres ; le segment 1 est la piste horizontale.
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(500, 300));
        var edge = _fixture.Edge(a, b);
        edge.Routing = EdgeRouting.Manhattan;
        _fixture.Load([a, b], [edge]);

        Editor.PreviewEditHandleDrag(edge.Id, 1, new Point2D(400, 250));
        Assert.Equal([new DiagramPoint(90, 250), new DiagramPoint(590, 250)], edge.Waypoints);

        // Plus bas, le second coin passerait sous la cible (y à partir de 300) : la piste s’arrête à 24 px d’elle.
        Editor.PreviewEditHandleDrag(edge.Id, 1, new Point2D(400, 400));
        Assert.Equal([new DiagramPoint(90, 276), new DiagramPoint(590, 276)], edge.Waypoints);
        Assert.True(Editor.Commit());

        // Le segment relié à la source reste en face d’elle, à 8 px de son coin.
        Editor.PreviewEditHandleDrag(edge.Id, 0, new Point2D(-100, 100));
        Assert.Equal([new DiagramPoint(8, 276), new DiagramPoint(590, 276)], edge.Waypoints);
        Assert.True(Editor.Commit());

        Editor.ResetEdgeRoute(edge.Id);
        Assert.Empty(edge.Waypoints);
        Editor.Undo();
        Assert.Equal(2, Editor.Document.Edges[0].Waypoints.Count);
    }

    [Fact]
    public void PoigneeSpline_DeplaceLePointPuisReinitialisation()
    {
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(500, 0));
        var edge = _fixture.Edge(a, b);
        edge.Routing = EdgeRouting.Spline;
        _fixture.Load([a, b], [edge]);

        Editor.PreviewEditHandleDrag(edge.Id, 0, new Point2D(340, 150));
        Assert.Equal([new DiagramPoint(340, 150)], edge.Waypoints);
        Editor.ResetEdgeRoute(edge.Id);
        Assert.Empty(edge.Waypoints);
    }

    [Fact]
    public void Spline_UneExtremiteBouge_LePointSuitAMiChemin()
    {
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(500, 0));
        var edge = _fixture.Edge(a, b);
        edge.Routing = EdgeRouting.Spline;
        edge.Waypoints = [new DiagramPoint(340, 150)];
        _fixture.Load([a, b], [edge]);

        Editor.PreviewMoveNodes(new Dictionary<Guid, Point2D> { [b.Id] = new(500, 0) }, new Vector2D(100, 40));

        Assert.Equal([new DiagramPoint(390, 170)], edge.Waypoints);
    }

    [Fact]
    public void ManhattanAutomatique_FormeDeplacee_CoinsFigesEnPlace()
    {
        // Cible plus bas : coins en (90, 200) et (590, 200), sous les centres.
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(500, 300));
        var edge = _fixture.Edge(a, b);
        edge.Routing = EdgeRouting.Manhattan;
        _fixture.Load([a, b], [edge]);

        // Un simple clic laisse le tracé automatique.
        var targetOnly = new Dictionary<Guid, Point2D> { [b.Id] = new(500, 300) };
        Editor.PreviewMoveNodes(targetOnly, new Vector2D(0, 0));
        Assert.Empty(edge.Waypoints);

        // La cible descend et glisse : la piste reste en place, le dernier coin suit la cible le long d’elle.
        Editor.PreviewMoveNodes(targetOnly, new Vector2D(30, 40));
        Assert.Equal([new DiagramPoint(90, 200), new DiagramPoint(620, 200)], edge.Waypoints);
        Assert.True(Editor.Commit());

        // Les deux formes ensemble : le tracé suit.
        var both = new Dictionary<Guid, Point2D> { [a.Id] = new(0, 0), [b.Id] = new(530, 340) };
        Editor.PreviewMoveNodes(both, new Vector2D(10, 20));
        Assert.Equal([new DiagramPoint(100, 220), new DiagramPoint(630, 220)], edge.Waypoints);
    }

    [Fact]
    public void ManhattanEcartes_FormeDeplacee_SansSautNiConfusion()
    {
        // Deux liens Manhattan partent du bas de la même source (centre x = 390) : l’un au milieu (390), l’autre à 32 px (422).
        var (a, b, c) = (_fixture.Node(300, 0), _fixture.Node(100, 300), _fixture.Node(500, 300));
        var (toB, toC) = (_fixture.Edge(a, b), _fixture.Edge(a, c));
        toB.Routing = toC.Routing = EdgeRouting.Manhattan;
        _fixture.Load([a, b, c], [toB, toC]);
        Assert.Equal(390, Editor.GetEdgeShape(toB.Id)!.Figure.Start.X, 6);
        Assert.Equal(422, Editor.GetEdgeShape(toC.Id)!.Figure.Start.X, 6);

        // La cible de droite glisse : le lien gelé garde son départ écarté, l’autre lien ne bouge pas.
        var targetOnly = new Dictionary<Guid, Point2D> { [c.Id] = new(500, 300) };
        Editor.PreviewMoveNodes(targetOnly, new Vector2D(10, 0));
        Assert.Equal(422, toC.Waypoints[0].X, 6);
        Assert.Equal(422, Editor.GetEdgeShape(toC.Id)!.Figure.Start.X, 6);
        Assert.Equal(390, Editor.GetEdgeShape(toB.Id)!.Figure.Start.X, 6);
        Assert.Empty(toB.Waypoints);
    }

    [Fact]
    public void Glissement_OrdreDesExtremitesFige_DenoueAuRelachement()
    {
        // A et C, à la même hauteur loin au-dessus de B, y arrivent côte à côte : A à gauche, C à droite.
        var (a, b, c) = (_fixture.Node(200, 200), new DiagramNode { X = 300, Y = 800, Width = 200, Height = 100 }, _fixture.Node(400, 200));
        var (fromA, fromC) = (_fixture.Edge(a, b), _fixture.Edge(c, b));
        _fixture.Load([a, b, c], [fromA, fromC]);
        double EndX(DiagramEdge edge) => Editor.GetEdgeShape(edge.Id)!.Figure.Segments[^1].End.X;
        Assert.True(EndX(fromA) < EndX(fromC));

        // C passe juste à gauche de A : pendant le geste, les arrivées gardent leur ordre (aucun saut), quitte à se croiser.
        var moved = new Dictionary<Guid, Point2D> { [c.Id] = new(400, 200) };
        Editor.PreviewMoveNodes(moved, new Vector2D(-220, 0));
        Assert.True(EndX(fromA) < EndX(fromC));

        // Au relâchement, elles sont dénouées.
        Editor.Commit();
        Assert.True(EndX(fromC) < EndX(fromA));
    }

    [Fact]
    public void CheminChoisi_GlissementSansSaut_LeLGardeSonCoin()
    {
        // Le Z de C vers B passerait sous A : C → B prend un L (un coin, arrivée à gauche de B).
        var a = new DiagramNode { X = 233, Y = 245, Width = 180, Height = 80 };
        var b = new DiagramNode { X = 345, Y = 387, Width = 180, Height = 80 };
        var c = new DiagramNode { X = 112, Y = 142, Width = 100, Height = 80 };
        var (fromA, fromC) = (_fixture.Edge(a, b), _fixture.Edge(c, b));
        fromA.Routing = fromC.Routing = EdgeRouting.Manhattan;
        _fixture.Load([a, b, c], [fromA, fromC]);
        List<Point2D> Points(DiagramEdge edge) =>
            ArchiViewer.Geometry.Paths.PathFlattening.Flatten(Editor.GetEdgeShape(edge.Id)!.Figure);
        var before = Points(fromC);
        Assert.Equal(3, before.Count);
        var otherBefore = Points(fromA);

        // C glisse de 6 px à droite : le L est figé en coin réglé, sa jambe suit C, l’autre lien ne bouge pas.
        var moved = new Dictionary<Guid, Point2D> { [c.Id] = new(112, 142) };
        Editor.PreviewMoveNodes(moved, new Vector2D(6, 0));
        var during = Points(fromC);
        Assert.Single(fromC.Waypoints);
        Assert.Equal(3, during.Count);
        Assert.Equal(before[1].X + 6, during[1].X, 6);
        Assert.Equal(before[1].Y, during[1].Y, 6);
        Assert.Equal(otherBefore, Points(fromA));

        Editor.Commit();
        Assert.Equal(3, Points(fromC).Count);
    }

    [Fact]
    public void ManhattanDroit_PisteTropCourte_SinonZ()
    {
        // Cible sous la source, centres décalés de 5 px (90 et 95) : la piste serait trop courte, le lien est droit.
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(5, 300));
        var edge = _fixture.Edge(a, b);
        edge.Routing = EdgeRouting.Manhattan;
        _fixture.Load([a, b], [edge]);

        // La cible glisse à droite et descend : centres décalés de 9 px, toujours droit, à mi-chemin ; la piste
        // (y = 200) reste en place.
        var targetOnly = new Dictionary<Guid, Point2D> { [b.Id] = new(5, 300) };
        Editor.PreviewMoveNodes(targetOnly, new Vector2D(4, 40));
        Assert.Equal([new DiagramPoint(94.5, 200)], edge.Waypoints);
        Assert.True(Editor.Commit());

        // La source glisse de 30 px : sa jambe la suit (124,5), celle de la cible reste (94,5) ; la piste ferait plus
        // de 12 px, le lien devient un Z.
        var sourceOnly = new Dictionary<Guid, Point2D> { [a.Id] = new(0, 0) };
        Editor.PreviewMoveNodes(sourceOnly, new Vector2D(30, 0));
        Assert.Equal([new DiagramPoint(124.5, 200), new DiagramPoint(94.5, 200)], edge.Waypoints);

        Editor.PreviewMoveNodes(sourceOnly, new Vector2D(200, 0));
        Assert.Equal([new DiagramPoint(294.5, 200), new DiagramPoint(94.5, 200)], edge.Waypoints);
    }

    [Fact]
    public void PoigneeInconnue_RienNeChange()
    {
        var (a, b) = (_fixture.Node(0, 0), _fixture.Node(500, 0));
        var edge = _fixture.Edge(a, b);
        edge.Routing = EdgeRouting.Spline;
        _fixture.Load([a, b], [edge]);

        Editor.PreviewEditHandleDrag(edge.Id, 1, new Point2D(340, 150));
        Assert.Empty(edge.Waypoints);
        Assert.False(Editor.Commit());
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
        edge.Routing = EdgeRouting.Spline;
        edge.Waypoints = [new DiagramPoint(3, 3)];
        _fixture.Load([a, b], [edge]);

        Assert.True(Editor.ApplyNodePositions(new Dictionary<Guid, Point2D> { [a.Id] = new(10, 20) }));
        Assert.Equal((10, 20), (a.X, a.Y));
        Assert.Empty(edge.Waypoints);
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
