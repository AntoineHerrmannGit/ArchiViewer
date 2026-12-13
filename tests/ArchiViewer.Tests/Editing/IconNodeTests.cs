using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.Text;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Editing;

public sealed class IconNodeTests
{
    private readonly EditorFixture _fixture = new();

    private ArchiViewer.Editing.DiagramEditor Editor => _fixture.Editor;

    private DiagramNode AddIcon(string title = "Cache") =>
        Editor.AddNode(new DiagramNode { Shape = DiagramShapeKind.Icon, Icon = "M0 0L24 24", Title = title, Width = 120 },
            new Point2D(500, 500), new Size2D(1800, 1100), cascade: false);

    [Fact]
    public void Hauteur_LogoPuisTitre()
    {
        var node = AddIcon();
        Assert.Equal(IconLayout.TitleTop(120) + 19 + IconLayout.Padding, node.Height);
        Assert.Equal(66, IconLayout.LogoSize(120), 6);
    }

    [Fact]
    public void Hauteur_SuitLeTitreEtLaLargeur()
    {
        var node = AddIcon();
        Editor.SetNodeTitle(node.Id, "Un titre bien plus long que la largeur de l’icône");
        Assert.Equal(Math.Ceiling(IconLayout.TitleTop(120) + 3 * 19 + IconLayout.Padding), node.Height);

        Editor.SetNodeTitle(node.Id, "");
        Assert.Equal(Math.Ceiling(IconLayout.Padding * 2 + IconLayout.LogoSize(120)), node.Height);
    }

    [Fact]
    public void SetShape_SeuleUneFormeAvecLogoDevientIcone()
    {
        var icon = AddIcon();
        var rectangle = Editor.AddShape(DiagramShapeKind.Rectangle, new Point2D(200, 200), new Size2D(1800, 1100));

        Editor.SetShape([icon.Id, rectangle.Id], DiagramShapeKind.Rectangle);
        Assert.Equal(DiagramNode.DefaultHeight, icon.Height);
        Assert.Equal("M0 0L24 24", icon.Icon);

        Editor.SetShape([icon.Id, rectangle.Id], DiagramShapeKind.Icon);
        Assert.Equal(DiagramShapeKind.Icon, icon.Shape);
        Assert.Equal(DiagramShapeKind.Rectangle, rectangle.Shape);
    }
}
