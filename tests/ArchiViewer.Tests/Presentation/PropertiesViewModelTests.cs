using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Presentation.Properties;
using ArchiViewer.Tests.Support;
using static ArchiViewer.Tests.Support.PresentationFixture;

namespace ArchiViewer.Tests.Presentation;

public sealed class PropertiesViewModelTests : IDisposable
{
    private readonly PresentationFixture _fixture = new();

    private PropertiesViewModel Properties => _fixture.Properties;

    public void Dispose() => _fixture.Dispose();

    [Fact]
    public void SansSelection_MessageDInvite()
    {
        Assert.True(Properties.IsEmpty);
        Assert.Equal("PROPRIÉTÉS", Properties.Header);
        Assert.False(Properties.Shape.IsVisible || Properties.Edge.IsVisible || Properties.Group.IsVisible || Properties.Layer.IsVisible);
    }

    [Fact]
    public void FormeSeule_ValeursAffichees()
    {
        var node = Node(title: "Titre");
        node.Filling = FillingStyle.Watercolor;
        node.BorderThickness = 4;
        node.FillColor = ColorEnum.Teal400;
        _fixture.Load([node]);

        _fixture.Diagram.SelectNode(node.Id);

        Assert.Equal("PROPRIÉTÉS DE LA FORME", Properties.Header);
        Assert.True(Properties.Shape.IsVisible);
        Assert.True(Properties.Layer.IsVisible);
        Assert.Equal("Titre", Properties.Shape.Title);
        Assert.Equal(FillingStyle.Watercolor, Properties.Shape.Filling);
        Assert.Equal(4, Properties.Shape.BorderThickness);
        Assert.Equal("Aucune image", Properties.Shape.ImageHint);
        Assert.Equal("Bleu sarcelle", Properties.Shape.FillColor.Swatches.Single(swatch => swatch.IsSelected).AccessibleName);
        Assert.True(Properties.Shape.TextColor.Swatches[0].IsSelected);
        Assert.Equal("Plan unique", Properties.Layer.SelectedOption?.Label);
    }

    [Fact]
    public void Texte_EnteteEtAlignement()
    {
        var node = Node();
        node.Shape = DiagramShapeKind.Text;
        _fixture.Load([node]);
        _fixture.Diagram.SelectNode(node.Id);

        Assert.Equal("PROPRIÉTÉS DU TEXTE", Properties.Header);
        Assert.True(Properties.Shape.IsText);

        Properties.Shape.TextAlignment = DiagramTextAlignment.Right;
        Assert.Equal(DiagramTextAlignment.Right, _fixture.Diagram.Editor.Document.Nodes[0].TextAlignment);

        Properties.Shape.Shape = DiagramShapeKind.Rectangle;
        Assert.Equal(DiagramNode.DefaultHeight, _fixture.Diagram.Editor.Document.Nodes[0].Height);
        Assert.Equal("PROPRIÉTÉS DE LA FORME", Properties.Header);
    }

    [Fact]
    public void Modifications_EnregistreesDansLHistorique()
    {
        var node = Node();
        _fixture.Load([node]);
        _fixture.Diagram.SelectNode(node.Id);

        Properties.Shape.BorderStyle = LineStyle.Dotted;
        Properties.Shape.BorderThickness = 6;
        Properties.Shape.Filling = FillingStyle.Striped;

        var edited = _fixture.Diagram.Editor.Document.Nodes[0];
        Assert.Equal((LineStyle.Dotted, 6, FillingStyle.Striped), (edited.BorderStyle, edited.BorderThickness, edited.Filling));
        Assert.Equal("Modifications non enregistrées", _fixture.Status);
        _fixture.Diagram.Undo();
        Assert.Equal(6, _fixture.Diagram.Editor.Document.Nodes[0].BorderThickness);
    }

    [Fact]
    public void Palette_ClicSurUneFamilleAppliqueLaTeinte300EtOuvreLesTeintes()
    {
        var node = Node();
        _fixture.Load([node]);
        _fixture.Diagram.SelectNode(node.Id);
        var palette = Properties.Shape.FillColor;

        palette.Swatches.Single(swatch => swatch.AccessibleName == "Rouge").Command.Execute(null);

        Assert.Equal(ColorEnum.Red300, _fixture.Diagram.Editor.Document.Nodes[0].FillColor);
        Assert.True(palette.AreShadesVisible);
        Assert.Equal(["Rouge 100", "Rouge 200", "Rouge 300", "Rouge 400", "Rouge 500"], palette.Shades.Select(shade => shade.AccessibleName));
        Assert.True(palette.Shades[2].IsSelected);

        palette.Shades[4].Command.Execute(null);
        Assert.Equal(ColorEnum.Red500, _fixture.Diagram.Editor.Document.Nodes[0].FillColor);
        Assert.True(palette.AreShadesVisible);

        palette.Swatches[0].Command.Execute(null);
        Assert.Equal(ColorEnum.Transparent, _fixture.Diagram.Editor.Document.Nodes[0].FillColor);
        Assert.False(palette.AreShadesVisible);
    }

    [Fact]
    public void PaletteDuTexte_CouleurDuTheme()
    {
        var node = Node();
        node.TextColor = ColorEnum.Graphite500;
        _fixture.Load([node]);
        _fixture.Diagram.SelectNode(node.Id);

        Properties.Shape.TextColor.Swatches[0].Command.Execute(null);

        Assert.Null(_fixture.Diagram.Editor.Document.Nodes[0].TextColor);
        Assert.True(Properties.Shape.TextColor.Swatches[0].IsSelected);
    }

    [Fact]
    public void Image_IntegreeEtRetiree()
    {
        var node = Node();
        _fixture.Load([node]);
        _fixture.Diagram.SelectNode(node.Id);
        _fixture.Dialogs.OpenResults.Enqueue(@"C:\images\photo.png");

        Properties.Shape.ChooseImageCommand.Execute(null);

        Assert.Equal([1, 2, 3], _fixture.Diagram.Editor.Document.Nodes[0].ImageData);
        Assert.Equal("photo.png (intégrée)", Properties.Shape.ImageHint);
        Assert.Equal("Image intégrée à la forme", _fixture.Status);

        Properties.Shape.RemoveImageCommand.Execute(null);
        Assert.Null(_fixture.Diagram.Editor.Document.Nodes[0].ImageData);
        Assert.Equal("Aucune image", Properties.Shape.ImageHint);
    }

    [Fact]
    public void Image_IllisibleSignalee()
    {
        var node = Node();
        _fixture.Load([node]);
        _fixture.Diagram.SelectNode(node.Id);
        _fixture.Dialogs.OpenResults.Enqueue("x.png");
        _fixture.Images.Failure = new InvalidDataException("format inconnu");

        Properties.Shape.ChooseImageCommand.Execute(null);

        Assert.Equal(["Impossible de charger cette image : format inconnu"], _fixture.Dialogs.Errors);
        Assert.Null(_fixture.Diagram.Editor.Document.Nodes[0].ImageData);
    }

    [Fact]
    public void Lien_ValeursEtOutilsSelonLeTrace()
    {
        var a = Node(title: "A");
        var b = Node(400, title: "B");
        var edge = Edge(a, b);
        _fixture.Load([a, b], [edge]);
        _fixture.Diagram.SelectEdge(edge.Id);

        Assert.Equal("PROPRIÉTÉS DU LIEN", Properties.Header);
        Assert.Equal(["A", "B"], Properties.Edge.NodeOptions.Select(option => option.Label));
        Assert.Equal("Cible", Properties.Edge.TargetTitle);
        Assert.False(Properties.Edge.ShowSplineTools);

        Properties.Edge.Routing = EdgeRouting.Spline;
        Assert.True(Properties.Edge.ShowSplineTools);
        Properties.Edge.Routing = EdgeRouting.Manhattan;
        Assert.True(Properties.Edge.ShowManhattanTools);
        Properties.Edge.ManhattanBendCount = 2;
        Assert.Equal(2, _fixture.Diagram.Editor.Document.Edges[0].ManhattanBendCount);

        Properties.Edge.ResetManhattanCommand.Execute(null);
        Assert.Equal(1, Properties.Edge.ManhattanBendCount);
        Assert.Equal("Tracé Manhattan réinitialisé", _fixture.Status);
    }

    [Fact]
    public void Lien_SourceEgaleALaCibleRefusee()
    {
        var a = Node();
        var b = Node(400);
        var edge = Edge(a, b);
        _fixture.Load([a, b], [edge]);
        _fixture.Diagram.SelectEdge(edge.Id);

        Properties.Edge.SourceId = b.Id;

        Assert.Equal(a.Id, Properties.Edge.SourceId);
        Assert.Equal(a.Id, _fixture.Diagram.Editor.Document.Edges[0].SourceId);
        Assert.Equal("Un lien doit relier deux formes distinctes", _fixture.Status);
    }

    [Fact]
    public void LienMultiCibles_ResumeDesCibles()
    {
        var a = Node(title: "A");
        var b = Node(400, title: "B");
        var c = Node(800, title: "C");
        var edge = Edge(a, b, c);
        _fixture.Load([a, b, c], [edge]);
        _fixture.Diagram.SelectEdge(edge.Id);

        Assert.True(Properties.Edge.HasMultipleTargets);
        Assert.Equal("Cibles (2)", Properties.Edge.TargetTitle);
        Assert.Equal("B, C", Properties.Edge.TargetsSummary);
        Assert.False(Properties.Edge.ShowManhattanTools);
    }

    [Fact]
    public void Groupe_ValeursCommunesEtModificationDeToutesLesFormes()
    {
        var group = Guid.NewGuid();
        var a = Node(group: group);
        var b = Node(400, group: group);
        b.Filling = FillingStyle.Striped;
        _fixture.Load([a, b]);
        _fixture.Diagram.SelectNode(a.Id);

        Assert.Equal("PROPRIÉTÉS DU GROUPE", Properties.Header);
        Assert.Equal("2 formes groupées — déplacées et modifiées ensemble.", Properties.Group.Summary);
        Assert.Null(Properties.Group.Filling);
        Assert.Equal(LineStyle.Solid, Properties.Group.BorderStyle);

        Properties.Group.Filling = FillingStyle.Watercolor;
        Assert.All(_fixture.Diagram.Editor.Document.Nodes, node => Assert.Equal(FillingStyle.Watercolor, node.Filling));

        Properties.Group.TextColor.Swatches.Single(swatch => swatch.AccessibleName == "Indigo").Command.Execute(null);
        Assert.All(_fixture.Diagram.Editor.Document.Nodes, node => Assert.Equal(ColorEnum.Indigo300, node.TextColor));
    }

    [Fact]
    public void SelectionMultipleNonGroupee_SeulLePlanEstPropose()
    {
        var a = Node();
        var b = Node(400);
        _fixture.Load([a, b]);
        _fixture.Diagram.Selection.SelectNodes([a.Id, b.Id], a.Id);

        Assert.False(Properties.IsEmpty);
        Assert.False(Properties.Shape.IsVisible || Properties.Group.IsVisible);
        Assert.True(Properties.Layer.IsVisible);
        Assert.Null(Properties.Layer.SelectedOption);
        Assert.Equal(["Arrière-plan", "Premier plan"], Properties.Layer.Options.Select(option => option.Label));
    }

    [Fact]
    public void Plan_ChoisiDansLaListe()
    {
        var a = Node();
        var b = Node(400);
        var c = Node(800);
        _fixture.Load([a, b, c]);
        _fixture.Diagram.SelectNode(a.Id);
        Assert.Equal(["Arrière-plan", "Plan 2", "Premier plan"], Properties.Layer.Options.Select(option => option.Label));

        Properties.Layer.SelectedOption = Properties.Layer.Options[1];

        Assert.Equal(1, _fixture.Diagram.Editor.GetLayerEntries().ToList().FindIndex(entry => entry.Id == a.Id));
        Assert.Equal("Plan 2", Properties.Layer.SelectedOption?.Label);
    }
}
