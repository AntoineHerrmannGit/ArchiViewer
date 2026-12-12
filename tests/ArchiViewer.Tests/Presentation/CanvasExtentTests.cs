using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Diagram;

namespace ArchiViewer.Tests.Presentation;

public sealed class CanvasExtentTests
{
    private static readonly Size2D Canvas = new(CanvasExtent.InitialWidth, CanvasExtent.InitialHeight);

    [Fact]
    public void ForView_VueDansLeCanevas_AucuneExtension()
    {
        var growth = CanvasExtent.ForView(new Point2D(900, 550), new Point2D(400, 300), new Size2D(800, 600), 1, Canvas);

        Assert.True(growth.IsEmpty);
    }

    [Fact]
    public void ForView_Dezoom_UnBlocDeChaqueCote()
    {
        // À 25 %, une vue de 1000 × 800 couvre 4000 × 3200 du canevas autour du point (900, 550) : il manque 1100 à
        // gauche et à droite, 1050 en haut et en bas, soit un bloc de chaque côté.
        var growth = CanvasExtent.ForView(new Point2D(900, 550), new Point2D(500, 400), new Size2D(1000, 800), 0.25, Canvas);

        Assert.Equal(new CanvasGrowth(
            CanvasExtent.GrowthWidth, CanvasExtent.GrowthHeight,
            CanvasExtent.GrowthWidth, CanvasExtent.GrowthHeight), growth);
    }

    [Fact]
    public void ForView_FenetrePlusLargeQueLeCanevas_ExtensionDuCoteQuiManque()
    {
        // Vue de 1900 de large calée sur le bord gauche : il manque 100 à droite.
        var growth = CanvasExtent.ForView(new Point2D(950, 550), new Point2D(950, 550), new Size2D(1900, 1100), 1, Canvas);

        Assert.Equal(new CanvasGrowth(0, 0, CanvasExtent.GrowthWidth, 0), growth);
    }
}
