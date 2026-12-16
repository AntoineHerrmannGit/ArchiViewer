using ArchiViewer.Layout.Recording;
using ArchiViewer.Presentation.Replay;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Presentation.Replay;

public class CostChartViewModelTests
{
    [Fact]
    public void Echelles_CommunesATouteLOptimisation()
    {
        var chart = new CostChartViewModel(TraceBuilder.TwoStarts());

        Assert.Equal(30, chart.MaximumIteration);
        Assert.Equal(2, chart.MaximumFaults);
        Assert.Equal(200, chart.MinimumCost);
        Assert.Equal(1000, chart.MaximumCost);
        Assert.Equal(0.5, chart.X(15));
        Assert.Equal(0.25, chart.NormalizedCost(400));
    }

    [Fact]
    public void CoutUnique_ZeroPartout()
    {
        var trace = new LayoutTrace(
            [TraceBuilder.Track("finition", LayoutTrackKind.Finish, null, TraceBuilder.Frame(0, 0, 50), TraceBuilder.Frame(0, 0, 50))],
            ["finition"]);
        var chart = new CostChartViewModel(trace);

        Assert.Equal(1, chart.MaximumIteration);
        Assert.Equal(1, chart.MaximumFaults);
        Assert.All(chart.Series[0].CostPoints(), point => Assert.Equal(0, point.Y));
    }

    [Fact]
    public void FautesGraves_EnMarches()
    {
        var series = new CostChartViewModel(TraceBuilder.TwoStarts()).Find("depart-0")!;

        Assert.Equal(
            [new ChartPoint(0, 1), new ChartPoint(10 / 30.0, 1), new ChartPoint(10 / 30.0, 0.5), new ChartPoint(20 / 30.0, 0.5)],
            series.FaultPoints());
        Assert.Equal(
            [new ChartPoint(0, 1), new ChartPoint(10 / 30.0, 0.75), new ChartPoint(20 / 30.0, 0.5)],
            series.CostPoints());
    }

    [Fact]
    public void CourbeConstruiteJusquALaPositionDuLecteur()
    {
        var series = new CostChartViewModel(TraceBuilder.TwoStarts()).Find("depart-0")!;

        // À l’itération 15, la piste continue : la dernière valeur est prolongée jusque-là.
        Assert.Equal(
            [new ChartPoint(0, 1), new ChartPoint(10 / 30.0, 1), new ChartPoint(10 / 30.0, 0.5), new ChartPoint(0.5, 0.5)],
            series.FaultPoints(0.5));
        Assert.Equal([new ChartPoint(0, 1), new ChartPoint(10 / 30.0, 0.75), new ChartPoint(0.5, 0.75)], series.CostPoints(0.5));
        // Au-delà de la fin de la piste, rien n’est prolongé.
        Assert.Equal(20 / 30.0, series.CostPoints(1)[^1].X);
        // Avant le début d’une piste, rien n’est tracé.
        Assert.Empty(new CostChartViewModel(TraceBuilder.TwoStarts()).Find("finition")!.CostPoints(0.5));
    }

    [Fact]
    public void CheminRetenu_MarqueDUneEtoile()
    {
        var chart = new CostChartViewModel(TraceBuilder.TwoStarts());

        Assert.Equal(["depart-0", "★ depart-1"], chart.Starts.Select(series => series.Name));
        Assert.True(chart.Find("affinage-0")!.IsRetained);
        Assert.Equal("0 faute grave, 4 croisements, coût 400", chart.Find("depart-1")!.Summary);
    }

    [Fact]
    public void Coches_DepartRetenuEtLesMeilleursDeparts()
    {
        var starts = Enumerable.Range(0, 9)
            .Select(index => TraceBuilder.Track($"depart-{index}", LayoutTrackKind.Start, null,
                TraceBuilder.Frame(0, 1, 1000), TraceBuilder.Frame(10, index == 8 ? 0 : 1, 900 - index * 10)))
            .ToList();
        // Le départ 0 est retenu, bien que noté moins bien que les autres ici.
        var chart = new CostChartViewModel(new LayoutTrace(starts, ["depart-0"]));

        var checkedIds = chart.Series.Where(series => series.IsChecked).Select(series => series.Id).ToList();
        Assert.Equal(["depart-0", "depart-4", "depart-5", "depart-6", "depart-7", "depart-8"], checkedIds);
    }

    [Fact]
    public void Phases_DepartsAffinageFinition()
    {
        var chart = new CostChartViewModel(TraceBuilder.TwoStarts());

        Assert.Equal(
            [new ChartPhase(0, "Départs"), new ChartPhase(20 / 30.0, "Affinage"), new ChartPhase(25 / 30.0, "Finition")],
            chart.Phases);
    }

    [Fact]
    public void Phases_ChangementDeMesureMarque()
    {
        var trace = TraceBuilder.TwoStarts();
        trace = trace with
        {
            Tracks = trace.Tracks
                .Select(track => track with { Measure = track.Kind == LayoutTrackKind.Start ? "tracé de recherche" : "tracé dessiné" })
                .ToList(),
        };

        var chart = new CostChartViewModel(trace);

        Assert.Equal(
            [new ChartPhase(0, "Départs (tracé de recherche)"), new ChartPhase(20 / 30.0, "Affinage (tracé dessiné)", true),
             new ChartPhase(25 / 30.0, "Finition (tracé dessiné)")],
            chart.Phases);
    }

    [Fact]
    public void ImageProche_ParmiCellesDejaTracees()
    {
        var series = new CostChartViewModel(TraceBuilder.TwoStarts()).Find("depart-0")!;

        Assert.Equal(10, series.FrameNear(0.6, untilX: 0.5)!.Iteration);
        Assert.Equal(20, series.FrameNear(0.6)!.Iteration);
    }

    [Fact]
    public void Textes_AuTexteExact()
    {
        var frame = TraceBuilder.Frame(12, 1, 681, stage: "Relocalisations");

        Assert.Equal("1 faute grave, 6 croisements, coût 681", CostTexts.Summary(frame.Cost));
        Assert.Equal("Relocalisations (itération 12)\nChevauchements : 1 ; liens sous une forme : 0\nCroisements : 6 ; coût : 681",
            CostTexts.Detail(frame));
        Assert.Equal("2 fautes graves", CostTexts.Count(2, "faute grave", "fautes graves"));
    }
}
