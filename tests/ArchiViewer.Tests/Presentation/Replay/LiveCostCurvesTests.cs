using ArchiViewer.Layout.Recording;
using ArchiViewer.Presentation.Replay;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Presentation.Replay;

public class LiveCostCurvesTests
{
    private static LayoutLivePoint Point(string id, LayoutTrackKind kind, int iteration, int crossings) =>
        new(id, $"Piste {id}", kind, kind == LayoutTrackKind.Start ? "tracé de recherche" : "tracé dessiné", iteration,
            new LayoutCost(0, 0, crossings, crossings * 100));

    [Fact]
    public void Graphique_RefaitAChaqueIntervalle_PistesDansLOrdre()
    {
        var timers = new FakeTimerFactory();
        using var live = new LiveCostCurves(timers);
        var timer = timers.Timers.Single();
        Assert.Equal(LiveCostCurves.RefreshInterval, timer.Interval);

        live.Report(Point("affinage-0", LayoutTrackKind.Refinement, 50, 1));
        live.Report(Point("depart-10", LayoutTrackKind.Start, 5, 4));
        live.Report(Point("depart-2", LayoutTrackKind.Start, 3, 6));
        live.Report(Point("depart-2", LayoutTrackKind.Start, 9, 2));
        Assert.Null(live.Chart);
        Assert.False(live.HasChart);

        timer.Fire();

        var chart = live.Chart!;
        Assert.True(live.HasChart);
        Assert.Equal(["depart-2", "depart-10", "affinage-0"], chart.Series.Select(series => series.Track.Id));
        Assert.All(chart.Series, series => Assert.True(series.IsChecked));
        Assert.Equal([3, 9], chart.Series[0].Track.Frames.Select(frame => frame.Iteration));
        Assert.Equal(50, chart.MaximumIteration);
        Assert.Contains(chart.Phases, phase => phase.Label == "Affinage (tracé dessiné)" && phase.IsMeasureChange);
        Assert.True(timer.IsRunning);
    }

    [Fact]
    public void SansNouvelleNote_GraphiqueGarde()
    {
        var timers = new FakeTimerFactory();
        using var live = new LiveCostCurves(timers);
        live.Report(Point("depart-0", LayoutTrackKind.Start, 1, 3));
        timers.Timers[0].Fire();
        var first = live.Chart;

        timers.Timers[0].Fire();

        Assert.Same(first, live.Chart);
    }

    [Fact]
    public void Dispose_ArreteLaMinuterie()
    {
        var timers = new FakeTimerFactory();
        var live = new LiveCostCurves(timers);

        live.Dispose();

        Assert.False(timers.Timers[0].IsRunning);
    }
}
