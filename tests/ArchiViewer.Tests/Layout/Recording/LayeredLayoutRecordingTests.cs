using System.Diagnostics;
using ArchiViewer.Analysis;
using ArchiViewer.Analysis.DotNet;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Layout.Layered;
using ArchiViewer.Layout.Recording;
using ArchiViewer.Tests.Analysis;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace ArchiViewer.Tests.Layout.Recording;

public sealed class LayeredLayoutRecordingTests(ITestOutputHelper output)
{
    private static readonly LayeredLayoutEngine Engine =
        new(new EdgeShapeBuilder(EdgeRouterCatalog.CreateDefault()), new LayeredLayoutOptions());

    private static DiagramNode Project(string name, double x) => new() { Title = name, X = x, Width = 160, Height = 60 };

    /// <summary>Douze projets mal rangés : la réduction des croisements a du travail.</summary>
    private static DiagramDocument Tangled()
    {
        var nodes = Enumerable.Range(0, 12).Select(index => Project($"P{index}", (11 - index) * 200)).ToList();
        var edges = Enumerable.Range(1, 11)
            .Select(index => new DiagramEdge { SourceId = nodes[index].Id, TargetId = nodes[index * 7 % index].Id, Routing = EdgeRouting.Manhattan })
            .ToList();
        return new DiagramDocument { Kind = DiagramKind.Dependencies, Nodes = nodes, Edges = edges };
    }

    [Fact]
    public void Enregistrement_NeChangePasLeResultat()
    {
        var document = Tangled();

        var alone = Engine.Compute(document);
        var recorded = Engine.Compute(document, recording: LayoutRecording.Default);

        Assert.Null(alone.Trace);
        Assert.Equal(alone.NodePositions, recorded.NodePositions);
        Assert.Equal(alone.Report, recorded.Report);
        Assert.All(alone.EdgeRoutes!, pair => Assert.Equal(pair.Value, recorded.EdgeRoutes![pair.Key]));
    }

    [Fact]
    public void Pistes_UneParDepart_PuisLaFinition()
    {
        var document = Tangled();
        var result = Engine.Compute(document, recording: LayoutRecording.Default);
        var trace = result.Trace!;

        var starts = trace.Tracks.Where(track => track.Kind == LayoutTrackKind.Start).ToList();
        Assert.Equal(2 + new LayeredLayoutOptions().ShuffledStarts, starts.Count);
        Assert.Equal("Départ 1 : ordre du document", starts[0].Name);
        Assert.Equal("Départ 3 : ordre mélangé 1", starts[2].Name);
        Assert.All(starts, track =>
        {
            Assert.Equal("Disposition actuelle", track.Frames[0].Stage);
            Assert.Equal("Ordre initial", track.Frames[1].Stage);
            Assert.Equal(track.Frames.Select(frame => frame.Iteration).Order(), track.Frames.Select(frame => frame.Iteration));
        });

        var finish = trace.Tracks[^1];
        Assert.Equal(LayoutTrackKind.Finish, finish.Kind);
        Assert.Equal([trace.RetainedStart!.Id, "finition"], trace.RetainedPath);
        Assert.Equal(trace.RetainedStart.Id, finish.ParentId);
        Assert.Equal(["Ordre retenu", "Points d’attache dénoués", "Résultat"], finish.Frames.Select(frame => frame.Stage));
        Assert.True(finish.Frames[0].Iteration > starts.Max(track => track.Frames[^1].Iteration));

        // La dernière image est exactement le résultat.
        var last = finish.Frames[^1];
        Assert.Equal(result.NodePositions, last.Positions);
        Assert.Equal(result.Report!.CrossingsAfter, last.Cost.Crossings);
        Assert.Equal(last.Cost.Crossings, last.Cost.Weighted);
        Assert.Equal(result.Report.CrossingsBefore, starts[0].Frames[0].Cost.Crossings);
    }

    [Fact]
    public void SolutionArchiViewer_SurcoutMesure()
    {
        var analyzer = new ServiceCollection().AddArchiViewerDotNetAnalysis().BuildServiceProvider()
            .GetRequiredService<ICodeAnalyzerCatalog>().Find("dotnet")!;
        var document = analyzer.Analyze(Path.Combine(SolutionWorkspace.RepositoryRoot, "ArchiViewer.slnx"), new AnalysisOptionValues()).Document;
        document.Kind = DiagramKind.Dependencies;

        var watch = Stopwatch.StartNew();
        var alone = Engine.Compute(document);
        var plain = watch.Elapsed;
        watch.Restart();
        var recorded = Engine.Compute(document, recording: LayoutRecording.Default);

        Assert.Equal(alone.NodePositions, recorded.NodePositions);
        var trace = recorded.Trace!;
        output.WriteLine($"{plain.TotalMilliseconds:0} ms sans, {watch.Elapsed.TotalMilliseconds:0} ms avec ; " +
                         $"{trace.Tracks.Sum(track => track.Frames.Count)} images ; retenu : {trace.RetainedStart!.Name}");
    }
}
