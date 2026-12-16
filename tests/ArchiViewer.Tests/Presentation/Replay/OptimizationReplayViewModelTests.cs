using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Layout.Recording;
using ArchiViewer.Presentation.Replay;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Presentation.Replay;

public class OptimizationReplayViewModelTests
{
    private readonly FakeTimerFactory _timers = new();

    private static DiagramDocument Before() =>
        new() { Nodes = [new DiagramNode { Id = TraceBuilder.Node, X = 0, Y = 0, Width = 100, Height = 50 }] };

    private OptimizationReplayViewModel Replay(LayoutTrace? trace = null) =>
        new(trace ?? TraceBuilder.TwoStarts(), Before(), "Disposition physique", _timers);

    [Fact]
    public void AuDepart_LeDepartRetenu_PuisLaSuiteDuCheminRetenu()
    {
        var replay = Replay();

        Assert.Equal("Relecture de l’optimisation : Disposition physique", replay.Title);
        Assert.Equal("depart-1", replay.Animated.Id);
        Assert.True(replay.Animated.IsAnimated);
        Assert.Equal(["depart-1", "depart-1", "depart-1", "affinage-0", "affinage-0", "finition", "finition"],
            replay.Steps.Select(step => step.Track.Id));
        Assert.Equal(0, replay.Position);
        Assert.Equal("Image 1 sur 7", replay.PositionText);
        Assert.Equal("depart-1 · Relaxation", replay.StageText);
        Assert.Equal("2 fautes graves, 10 croisements, coût 1000", replay.CostText);
        Assert.Equal(string.Empty, replay.EndMessage);
        Assert.Equal(0, replay.Chart.CurrentX);
    }

    [Fact]
    public void FinDuCheminRetenu_DispositionRetenue()
    {
        var replay = Replay();

        replay.LastCommand.Execute(null);

        Assert.True(replay.IsAtEnd);
        Assert.Equal("finition · Résultat", replay.StageText);
        Assert.Equal("Disposition retenue : depart-1 (0 faute grave, 2 croisements, coût 200)", replay.EndMessage);
        Assert.Equal(1, replay.Chart.CurrentX);
    }

    [Fact]
    public void DepartNonRetenu_SArreteASaFin_ComparéAuDepartRetenu()
    {
        var replay = Replay();

        replay.Animated = replay.Chart.Find("depart-0")!;
        replay.LastCommand.Execute(null);

        Assert.Equal(["depart-0", "depart-0", "depart-0"], replay.Steps.Select(step => step.Track.Id));
        Assert.True(replay.Chart.Find("depart-0")!.IsAnimated);
        Assert.False(replay.Chart.Find("depart-1")!.IsAnimated);
        Assert.Equal("Non retenu : 1 faute grave, 6 croisements, coût 600, contre 0 faute grave, 4 croisements, coût 400 pour depart-1",
            replay.EndMessage);
    }

    [Fact]
    public void ChangerDePiste_GardeLIteration()
    {
        var replay = Replay();
        replay.Position = 2; // depart-1, itération 15

        replay.Animated = replay.Chart.Find("depart-0")!;

        Assert.Equal(1, replay.Position); // depart-0, itération 10 : la dernière avant 15
        Assert.Equal(10, replay.Current.Frame.Iteration);
    }

    [Fact]
    public void Affinage_JoueSonDepartParentDAbord()
    {
        var replay = Replay();

        replay.Animated = replay.Chart.Find("affinage-0")!;

        Assert.Equal(["depart-1", "depart-1", "depart-1", "affinage-0", "affinage-0", "finition", "finition"],
            replay.Steps.Select(step => step.Track.Id));
    }

    [Fact]
    public void Glissement_PositionsInterpolees_TraceAutomatique()
    {
        var replay = Replay();
        replay.Animated = replay.Chart.Find("depart-0")!; // x : 0, 10, 20

        replay.Position = 0.5;

        Assert.Equal(new Point2D(5, 0), replay.Displayed.Positions[TraceBuilder.Node]);
        Assert.Null(replay.Displayed.Routes);
        Assert.Equal(5 / 30.0, replay.Chart.CurrentX, 9);
        Assert.Equal("Image 1 sur 3", replay.PositionText);
    }

    [Fact]
    public void Lecture_AvanceAChaqueTop_PuisSArreteALaFin()
    {
        var replay = Replay();
        var timer = _timers.Timers.Single();

        replay.PlayPauseCommand.Execute(null);
        Assert.True(replay.IsPlaying);
        Assert.Equal("⏸", replay.PlayPauseLabel);
        timer.Fire();
        Assert.Equal(30.0 / 400, replay.Position, 9);

        replay.Speed = 4;
        for (var tick = 0; tick < 200 && replay.IsPlaying; tick++)
            timer.Fire();

        Assert.False(replay.IsPlaying);
        Assert.True(replay.IsAtEnd);
        Assert.Equal("▶", replay.PlayPauseLabel);

        // Relancer depuis la fin repart du début.
        replay.PlayPauseCommand.Execute(null);
        Assert.Equal(0, replay.Position);
        Assert.True(replay.IsPlaying);
    }

    [Fact]
    public void PasAPas_ArreteLaLecture()
    {
        var replay = Replay();
        replay.PlayPauseCommand.Execute(null);
        _timers.Timers.Single().Fire();

        replay.NextCommand.Execute(null);
        Assert.False(replay.IsPlaying);
        Assert.Equal(1, replay.Position);
        replay.NextCommand.Execute(null);
        replay.PreviousCommand.Execute(null);
        Assert.Equal(1, replay.Position);
        replay.FirstCommand.Execute(null);
        Assert.Equal(0, replay.Position);
        replay.PreviousCommand.Execute(null);
        Assert.Equal(0, replay.Position);
    }

    [Fact]
    public void CoordonneesNegatives_DecalageCommunATouteLaRelecture()
    {
        var trace = new LayoutTrace(
            [TraceBuilder.Track("finition", LayoutTrackKind.Finish, null, TraceBuilder.Frame(0, 0, 10, x: -40), TraceBuilder.Frame(1, 0, 5, x: 20))],
            ["finition"]);
        var replay = Replay(trace);

        Assert.Equal(new Point2D(0, 0), replay.Displayed.Positions[TraceBuilder.Node]);
        replay.LastCommand.Execute(null);
        Assert.Equal(new Point2D(60, 0), replay.Displayed.Positions[TraceBuilder.Node]);
        Assert.Equal("Aucun départ n’a fait mieux que la disposition actuelle, qui est gardée (0 faute grave, 0 croisement, coût 5)",
            replay.EndMessage);
    }

    [Fact]
    public void Fermer_PrevientLaVue_EtLibereLaMinuterie()
    {
        var replay = Replay();
        var closed = false;
        replay.Closed += (_, _) => closed = true;
        replay.PlayPauseCommand.Execute(null);

        replay.CloseCommand.Execute(null);
        replay.Dispose();

        Assert.True(closed);
        Assert.False(_timers.Timers.Single().IsRunning);
    }
}
