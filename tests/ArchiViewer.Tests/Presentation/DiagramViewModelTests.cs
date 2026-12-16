using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Tests.Support;
using static ArchiViewer.Tests.Support.PresentationFixture;

namespace ArchiViewer.Tests.Presentation;

public sealed class DiagramViewModelTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();

    private DiagramViewModel Diagram => _fixture.Diagram;

    public void Dispose() => _fixture.Dispose();

    [Fact]
    public void Chargement_CreeUnElementParFormeEtParLien_AvecLesPlans()
    {
        var a = Node(title: "A");
        var b = Node(400, title: "B");
        a.LayerOrder = 5;
        var edge = Edge(a, b);
        _fixture.Load([a, b], [edge]);

        Assert.Equal(3, Diagram.Items.Count);
        Assert.True(Diagram.TryGetNodeItem(a.Id, out var nodeItem));
        Assert.True(Diagram.TryGetEdgeItem(edge.Id, out var edgeItem));
        Assert.NotNull(edgeItem.Shape);
        Assert.Equal(nodeItem.Node.LayerOrder * 2 + 1, nodeItem.ZIndex);
        Assert.Equal(edgeItem.Edge.LayerOrder * 2, edgeItem.ZIndex);
    }

    [Fact]
    public void AjoutDeForme_SelectionneLaFormeAuCentreDeLaVue()
    {
        Diagram.ViewportCenter = new Point2D(500, 400);

        _fixture.Shell.Toolbox.Libraries.Groups[0].Items.Single(item => item.Name == "Ellipse").AddCommand.Execute(null);

        var node = Assert.Single(Diagram.Editor.Document.Nodes);
        Assert.Equal(DiagramShapeKind.Ellipse, node.Shape);
        Assert.Equal("Ellipse", node.Title);
        Assert.Equal(500 - node.Width / 2, node.X);
        Assert.Equal(new[] { node.Id }, Diagram.Selection.NodeIds);
        Assert.True(Diagram.Nodes.Single().IsSelected);
        Assert.Equal("Forme ajoutée : Ellipse", _fixture.Status);
    }

    [Fact]
    public void ClicSurUneFormeGroupee_SelectionneToutLeGroupe()
    {
        var group = Guid.NewGuid();
        var a = Node(group: group);
        var b = Node(300, group: group);
        var c = Node(600);
        _fixture.Load([a, b, c]);

        var capture = Diagram.PointerDownOnNode(a.Id, new Point2D(110, 110), control: false, clickCount: 1);

        Assert.True(capture);
        Assert.Equal(new HashSet<Guid> { a.Id, b.Id }, Diagram.Selection.NodeIds.ToHashSet());
        Assert.Equal(a.Id, Diagram.Selection.PrimaryNodeId);
    }

    [Fact]
    public void CtrlClic_AjouteEtRetireUnGroupeEntier()
    {
        var group = Guid.NewGuid();
        var a = Node();
        var b = Node(300, group: group);
        var c = Node(600, group: group);
        _fixture.Load([a, b, c]);
        Diagram.SelectNode(a.Id);

        Diagram.PointerDownOnNode(b.Id, default, control: true, clickCount: 1);
        Assert.Equal(3, Diagram.Selection.NodeIds.Count);
        Assert.Equal(b.Id, Diagram.Selection.PrimaryNodeId);

        Diagram.PointerDownOnNode(c.Id, default, control: true, clickCount: 1);
        Assert.Equal(new[] { a.Id }, Diagram.Selection.NodeIds);
        Assert.Equal(a.Id, Diagram.Selection.PrimaryNodeId);
    }

    [Fact]
    public void DeplacementDeFormes_UneSeuleEntreeDHistorique_SansCoordonneesNegatives()
    {
        var a = Node(100, 100);
        var b = Node(300, 20);
        _fixture.Load([a, b]);
        Diagram.Selection.SelectNodes([a.Id, b.Id], a.Id);

        Diagram.PointerDownOnNode(a.Id, new Point2D(120, 120), false, 1);
        Diagram.PointerMove(new Point2D(100, 80));
        Diagram.PointerMove(new Point2D(70, 60));
        Diagram.PointerUp(new Point2D(70, 60));

        var nodes = Diagram.Editor.Document.Nodes;
        Assert.Equal((50, 40), (nodes[0].X, nodes[0].Y));
        Assert.Equal((250, 0), (nodes[1].X, nodes[1].Y));
        Assert.Equal("Modifications non enregistrées", _fixture.Status);

        Diagram.Undo();
        Assert.Equal((100, 100), (Diagram.Editor.Document.Nodes[0].X, Diagram.Editor.Document.Nodes[0].Y));
        Assert.Equal("Version enregistrée restaurée", _fixture.Status);
        Assert.Equal(2, Diagram.Selection.NodeIds.Count);
    }

    [Fact]
    public void ClicSansDeplacement_NEnregistreRien()
    {
        var a = Node();
        _fixture.Load([a]);

        Diagram.PointerDownOnNode(a.Id, new Point2D(110, 110), false, 1);
        Diagram.PointerUp(new Point2D(110, 110));

        Assert.False(Diagram.Editor.CanUndo);
    }

    [Fact]
    public void RectangleDeSelection_SelectionneLesGroupesTouches()
    {
        var group = Guid.NewGuid();
        var a = Node(100, 100, group);
        var b = Node(900, 900, group);
        var c = Node(400, 100);
        _fixture.Load([a, b, c]);

        Assert.True(Diagram.PointerDownOnCanvas(new Point2D(50, 50)));
        Diagram.PointerMove(new Point2D(52, 52));
        Assert.False(Diagram.IsMarqueeVisible);
        Diagram.PointerMove(new Point2D(150, 150));
        Assert.True(Diagram.IsMarqueeVisible);
        Diagram.PointerUp(new Point2D(150, 150));

        Assert.Null(Diagram.MarqueeBounds);
        Assert.Equal(new HashSet<Guid> { a.Id, b.Id }, Diagram.Selection.NodeIds.ToHashSet());
        Assert.Equal("2 formes sélectionnées", _fixture.Status);
    }

    [Fact]
    public void ClicSurLeFond_VideLaSelection()
    {
        var a = Node();
        _fixture.Load([a]);
        Diagram.SelectNode(a.Id);

        Diagram.PointerDownOnCanvas(new Point2D(10, 10));
        Diagram.PointerUp(new Point2D(11, 11));

        Assert.True(Diagram.Selection.IsEmpty);
    }

    [Fact]
    public void CreationDeLien_SourcePuisCible_AvecLesChoixDeLaBoiteAOutils()
    {
        var a = Node(title: "A");
        var b = Node(400, title: "B");
        _fixture.Load([a, b]);
        Diagram.NewEdgeDirection = EdgeDirection.Both;
        Diagram.NewEdgeRouting = EdgeRouting.Spline;

        Diagram.StartConnection();
        Assert.Equal("Cliquez sur la forme source, puis sur la forme cible, ou glissez de l’une à l’autre", _fixture.Status);
        // Un clic (appui puis relâchement sans glisser) choisit la source.
        Assert.True(Diagram.PointerDownOnNode(a.Id, default, false, 1));
        Diagram.PointerUp(default);
        Assert.Equal("Source : A. Cliquez sur une forme cible.", _fixture.Status);
        Diagram.PointerDownOnNode(a.Id, default, false, 1);
        Assert.Empty(Diagram.Editor.Document.Edges);
        Diagram.PointerDownOnNode(b.Id, default, false, 1);

        var edge = Assert.Single(Diagram.Editor.Document.Edges);
        Assert.Equal((a.Id, b.Id, EdgeDirection.Both, EdgeRouting.Spline), (edge.SourceId, edge.TargetId, edge.Direction, edge.Routing));
        Assert.False(Diagram.IsConnectionMode);
        Assert.Equal("Lien créé", _fixture.Status);
        Assert.Single(Diagram.Edges);
    }

    [Fact]
    public void CreationDeLien_AnnuleeParUnClicSurLeFond()
    {
        _fixture.Load([Node()]);
        Diagram.StartConnection();

        Assert.False(Diagram.PointerDownOnCanvas(new Point2D(5, 5)));

        Assert.False(Diagram.IsConnectionMode);
        Assert.Equal("Création du lien annulée", _fixture.Status);
    }

    [Fact]
    public void Suppression_FormesPuisLien_AvecLesMessages()
    {
        var a = Node();
        var b = Node(400);
        var c = Node(800);
        var ab = Edge(a, b);
        var bc = Edge(b, c);
        _fixture.Load([a, b, c], [ab, bc]);

        Diagram.SelectNode(a.Id);
        Diagram.DeleteSelection();
        Assert.Equal("Forme supprimée", _fixture.Status);
        Assert.Equal(2, Diagram.Editor.Document.Nodes.Count);
        Assert.False(Diagram.TryGetEdgeItem(ab.Id, out _));

        Diagram.PointerDownOnEdge(bc.Id);
        Assert.Equal("Lien sélectionné — modifiez ses propriétés dans la colonne de droite", _fixture.Status);
        Diagram.DeleteSelection();
        Assert.Equal("Lien supprimé", _fixture.Status);
        Assert.Empty(Diagram.Editor.Document.Edges);
        Assert.True(Diagram.Selection.IsEmpty);
    }

    [Fact]
    public void GrouperEtDegrouper_CommandesDisponiblesSelonLaSelection()
    {
        var a = Node();
        var b = Node(400);
        _fixture.Load([a, b]);
        Assert.False(Diagram.GroupCommand.CanExecute(null));

        Diagram.Selection.SelectNodes([a.Id, b.Id], a.Id);
        Assert.True(Diagram.GroupCommand.CanExecute(null));
        Assert.False(Diagram.UngroupCommand.CanExecute(null));

        Diagram.GroupCommand.Execute(null);
        Assert.Equal("Formes groupées — elles se déplacent ensemble", _fixture.Status);
        Assert.NotNull(a.GroupId);
        Assert.True(Diagram.UngroupCommand.CanExecute(null));

        Diagram.UngroupCommand.Execute(null);
        Assert.Equal("Groupes dissociés", _fixture.Status);
        Assert.Null(Diagram.Editor.Document.Nodes[0].GroupId);
    }

    [Fact]
    public void EditionDuTitreSurPlace_EntreeValideEtEchapAnnule()
    {
        var a = Node(title: "Avant");
        _fixture.Load([a]);

        Diagram.PointerDownOnNode(a.Id, default, false, clickCount: 2);
        Assert.True(Diagram.TryGetNodeItem(a.Id, out var item));
        Assert.True(item.IsEditingTitle);
        Assert.Equal("Avant", item.EditingText);

        item.EditingText = "Pendant";
        Assert.Equal("Pendant", Diagram.Editor.Document.Nodes[0].Title);
        Diagram.FinishTitleEdit(commit: false);
        Assert.Equal("Avant", Diagram.Editor.Document.Nodes[0].Title);
        Assert.False(Diagram.Editor.CanUndo);

        Diagram.BeginTitleEdit(a.Id);
        Diagram.EditingNode!.EditingText = "Après";
        Diagram.FinishTitleEdit(commit: true);
        Assert.Equal("Après", Diagram.Editor.Document.Nodes[0].Title);
        Assert.True(Diagram.Editor.CanUndo);
        Assert.False(item.IsEditingTitle);
    }

    [Fact]
    public void EditionDuTitre_ValideeAvantAnnuler()
    {
        var a = Node(title: "Avant");
        _fixture.Load([a]);
        Diagram.BeginTitleEdit(a.Id);
        Diagram.EditingNode!.EditingText = "Après";

        Diagram.Undo();

        Assert.Equal("Avant", Diagram.Editor.Document.Nodes[0].Title);
        Assert.Null(Diagram.EditingNode);
    }

    [Fact]
    public void DeplacementDuLibelle_UneEntreeDHistorique()
    {
        var a = Node(100, 100);
        var b = Node(600, 100);
        var edge = Edge(a, b);
        edge.Label = "libellé";
        _fixture.Load([a, b], [edge]);

        Assert.True(Diagram.PointerDownOnEdgeLabel(edge.Id, new Point2D(300, 150)));
        Diagram.PointerMove(new Point2D(320, 160));
        Diagram.PointerUp(new Point2D(320, 160));

        var moved = Diagram.Editor.Document.Edges[0];
        Assert.Equal(20, moved.LabelOffsetAlong, 6);
        Assert.Equal(10, moved.LabelOffsetPerpendicular, 6);
        Assert.Equal("Position du libellé de lien modifiée", _fixture.Status);
        Assert.Equal(edge.Id, Diagram.Selection.EdgeId);
    }

    [Fact]
    public void PoigneeManhattan_DeplaceLeSegmentEtMetAJourLeMessage()
    {
        var a = Node(100, 100);
        var b = Node(600, 400);
        var edge = Edge(a, b);
        edge.Routing = EdgeRouting.Manhattan;
        _fixture.Load([a, b], [edge]);
        Diagram.SelectEdge(edge.Id);
        Assert.True(Diagram.TryGetEdgeItem(edge.Id, out var item));

        // Cible plus bas : coins en (190, 300) et (690, 300), sous les centres ; la poignée 1 est sur la piste horizontale.
        var handle = Assert.Single(item.EditHandles, candidate => candidate.Index == 1);
        Diagram.PointerDownOnEditHandle(edge.Id, handle.Index, handle.Position);
        Diagram.PointerMove(handle.Position + new Vector2D(0, 40));
        Diagram.PointerUp(handle.Position + new Vector2D(0, 40));

        Assert.Equal([new DiagramPoint(190, 340), new DiagramPoint(690, 340)], Diagram.Editor.Document.Edges[0].Waypoints);
        Assert.Equal("Segment du tracé Manhattan déplacé", _fixture.Status);
    }

    [Fact]
    public void Plans_PremierPlanEtArrierePlan()
    {
        var a = Node();
        var b = Node(400);
        _fixture.Load([a, b]);
        Diagram.SelectNode(a.Id);

        Diagram.MoveToFrontCommand.Execute(null);

        Assert.Equal("Ordre des plans modifié", _fixture.Status);
        Assert.True(Diagram.TryGetNodeItem(a.Id, out var itemA));
        Assert.True(Diagram.TryGetNodeItem(b.Id, out var itemB));
        Assert.True(itemA.ZIndex > itemB.ZIndex);

        _fixture.Diagram.Status.Message = string.Empty;
        Diagram.MoveToFrontCommand.Execute(null);
        Assert.Equal(string.Empty, _fixture.Status);
    }

    [Fact]
    public void AnnulerPuisRetablir_MessagesEtSelectionDuLienConservee()
    {
        var a = Node();
        var b = Node(400);
        var edge = Edge(a, b);
        _fixture.Load([a, b], [edge]);
        Diagram.SelectEdge(edge.Id);
        Diagram.Editor.SetEdgeLabel(edge.Id, "x");
        Diagram.Editor.SetEdgeLabel(edge.Id, "y");

        Diagram.Undo();
        Assert.Equal("Annulation effectuée", _fixture.Status);
        Assert.Equal(edge.Id, Diagram.Selection.EdgeId);
        Assert.Equal("x", Diagram.Editor.Document.Edges[0].Label);

        Diagram.Redo();
        Assert.Equal("Action rétablie", _fixture.Status);
        Assert.Equal("y", Diagram.Editor.Document.Edges[0].Label);
    }

    [Fact]
    public void Zoom_BorneEtArrondi()
    {
        Assert.Equal(2.5, Diagram.SetZoom(9));
        Assert.Equal(0.25, Diagram.SetZoom(0.1));
        Diagram.SetZoom(1);
        Diagram.ZoomInCommand.Execute(null);
        Assert.Equal(1.1, Diagram.Zoom);
        Diagram.ZoomOutCommand.Execute(null);
        Diagram.ZoomOutCommand.Execute(null);
        Assert.Equal(0.9, Diagram.Zoom);
    }

    [Fact]
    public void ExtensionDuCanevas_DecaleLeDiagrammeEtLeGesteEnCours()
    {
        var a = Node(100, 100);
        _fixture.Load([a]);
        Diagram.SelectNode(a.Id);
        Diagram.PointerDownOnNode(a.Id, new Point2D(110, 110), false, 1);

        Diagram.ExpandCanvas(new CanvasGrowth(1800, 0, 0, 1104));

        Assert.Equal((3600, 2204), (Diagram.CanvasWidth, Diagram.CanvasHeight));
        Assert.Equal(1900, Diagram.Editor.Document.Nodes[0].X);
        Diagram.PointerMove(new Point2D(1920, 110));
        Assert.Equal(1910, Diagram.Editor.Document.Nodes[0].X);
    }

    [Fact]
    public void ModeMain_SymboleEtInfobulle()
    {
        Assert.Equal("↖", Diagram.InteractionModeSymbol);
        Diagram.ToggleHandModeCommand.Execute(null);
        Assert.True(Diagram.IsHandMode);
        Assert.Equal("✋", Diagram.InteractionModeSymbol);
        Assert.Equal("Glisser pour déplacer le diagramme; cliquer pour basculer en mode sélection", Diagram.InteractionModeToolTip);
    }

    [Fact]
    public void SaisieDeTexte_FusionneeJusquALaPause()
    {
        var a = Node(title: "");
        _fixture.Load([a]);
        Diagram.SelectNode(a.Id);
        var timer = Assert.Single(_fixture.Timers.Timers);
        Assert.Equal(TimeSpan.FromMilliseconds(750), timer.Interval);

        _fixture.Properties.Shape.Title = "a";
        _fixture.Properties.Shape.Title = "ab";
        Assert.True(timer.IsRunning);
        timer.Fire();
        _fixture.Properties.Shape.Title = "abc";

        Diagram.Undo();
        Assert.Equal("ab", Diagram.Editor.Document.Nodes[0].Title);
        Diagram.Undo();
        Assert.Equal("", Diagram.Editor.Document.Nodes[0].Title);
    }
}
