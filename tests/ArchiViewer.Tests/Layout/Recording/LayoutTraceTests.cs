using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Tests.Layout.Recording;

public class LayoutTraceTests
{
    private static LayoutTrack Track(string id, LayoutTrackKind kind) =>
        new(id, id, kind, null, [new LayoutFrame(0, "Départ", new Dictionary<Guid, Point2D>(), new LayoutCost(1, 2, 3, 4))]);

    [Fact]
    public void DepartRetenu_EstLePremierDepartDuChemin()
    {
        var trace = new LayoutTrace(
            [Track("depart-0", LayoutTrackKind.Start), Track("depart-1", LayoutTrackKind.Start),
             Track("affinage-0", LayoutTrackKind.Refinement), Track("finition", LayoutTrackKind.Finish)],
            ["depart-1", "affinage-0", "finition"]);

        Assert.Equal("depart-1", trace.RetainedStart!.Id);
        Assert.True(trace.IsRetained("affinage-0"));
        Assert.False(trace.IsRetained("depart-0"));
        Assert.Null(trace.Find("inconnue"));
    }

    [Fact]
    public void SansDepartRetenu_Null()
    {
        var trace = new LayoutTrace([Track("finition", LayoutTrackKind.Finish)], ["finition"]);
        Assert.Null(trace.RetainedStart);
    }

    [Fact]
    public void FautesGraves_ChevauchementsEtLiensSousUneForme()
    {
        Assert.Equal(3, new LayoutCost(1, 2, 3, 4).SeriousFaults);
    }
}
