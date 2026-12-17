using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Layout;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Layout.Recording;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ArchiViewer.Tests.Layout.Recording;

public sealed class PhysicsLayoutRecordingTests
{
    private static readonly IEdgeShapeBuilder EdgeShapes =
        new ServiceCollection().AddArchiViewerGeometry().BuildServiceProvider().GetRequiredService<IEdgeShapeBuilder>();

    private static PhysicsLayoutEngine Engine() => new(EdgeShapes);

    private static DiagramNode Node(double x, double y) => new() { X = x, Y = y, Width = 180, Height = 100 };

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target) => new() { SourceId = source.Id, TargetId = target.Id };

    /// <summary>A–D et B–C forment un X : l’optimisation le défait.</summary>
    private static DiagramDocument Crossed()
    {
        var a = Node(0, 0);
        var b = Node(500, 0);
        var c = Node(0, 400);
        var d = Node(500, 400);
        return new DiagramDocument { Nodes = [a, b, c, d], Edges = [Edge(a, d), Edge(b, c)] };
    }

    [Fact]
    public void SansDemande_PasDEnregistrement()
    {
        Assert.Null(Engine().Compute(Crossed()).Trace);
    }

    [Fact]
    public void Enregistrement_NeChangePasLeResultat_Demo()
    {
        var document = TestServices.Serializer.Deserialize(File.ReadAllText(TestServices.DemoPath));

        var alone = Engine().Compute(document.Clone());
        var recorded = Engine().Compute(document.Clone(), recording: LayoutRecording.Default);

        Assert.Equal(alone.NodePositions.OrderBy(pair => pair.Key), recorded.NodePositions.OrderBy(pair => pair.Key));
        Assert.Equal(alone.Report, recorded.Report);

        // Les départs sont notés comme le moteur les a jugés : aucun ne finit mieux que le départ retenu.
        var trace = recorded.Trace!;
        var retained = trace.RetainedStart!.Frames[^1].Cost;
        Assert.All(trace.Tracks.Where(track => track.Kind == LayoutTrackKind.Start), track =>
        {
            Assert.Equal("tracé de recherche", track.Measure);
            var cost = track.Frames[^1].Cost;
            Assert.False((cost.Overlaps, cost.EdgesThroughShapes).CompareTo((retained.Overlaps, retained.EdgesThroughShapes)) < 0);
            if ((cost.Overlaps, cost.EdgesThroughShapes) == (retained.Overlaps, retained.EdgesThroughShapes))
                Assert.True(cost.Weighted >= retained.Weighted - 1e-6);
        });
        Assert.All(trace.Tracks.Where(track => track.Kind != LayoutTrackKind.Start), track => Assert.Equal("tracé dessiné", track.Measure));
    }

    [Fact]
    public void Direct_NotesPublieesSansChangerLeResultat()
    {
        var document = Crossed();
        var live = new LivePointCollector();

        var alone = Engine().Compute(document.Clone(), recording: LayoutRecording.Default);
        var followed = Engine().Compute(document.Clone(), recording: new LayoutRecording(Live: live));

        Assert.Equal(alone.NodePositions.OrderBy(pair => pair.Key), followed.NodePositions.OrderBy(pair => pair.Key));
        var points = live.Points;
        Assert.NotEmpty(points);
        Assert.All(points, point => Assert.NotNull(followed.Trace!.Find(point.TrackId)));
        Assert.All(points.Where(point => point.Kind == LayoutTrackKind.Start), point => Assert.Equal("tracé de recherche", point.Measure));
        Assert.All(points.Where(point => point.Kind != LayoutTrackKind.Start), point => Assert.Equal("tracé dessiné", point.Measure));
        // Dans une piste, les notes arrivent dans l’ordre du calcul.
        Assert.All(points.GroupBy(point => point.TrackId), track =>
            Assert.Equal(track.Select(point => point.Iteration).Order(), track.Select(point => point.Iteration)));
    }

    [Fact]
    public void Enregistrement_Deterministe()
    {
        var document = Crossed();
        var first = Engine().Compute(document.Clone(), recording: LayoutRecording.Default).Trace!;
        var second = Engine().Compute(document.Clone(), recording: LayoutRecording.Default).Trace!;

        Assert.Equal(first.RetainedPath, second.RetainedPath);
        Assert.Equal(first.Tracks.Count, second.Tracks.Count);
        foreach (var (one, other) in first.Tracks.Zip(second.Tracks))
        {
            Assert.Equal(one.Id, other.Id);
            Assert.Equal(one.Frames.Select(frame => (frame.Iteration, frame.Stage, frame.Cost)),
                other.Frames.Select(frame => (frame.Iteration, frame.Stage, frame.Cost)));
            Assert.Equal(one.Frames.Select(frame => frame.Positions.OrderBy(pair => pair.Key).ToArray()),
                other.Frames.Select(frame => frame.Positions.OrderBy(pair => pair.Key).ToArray()));
        }
    }

    [Fact]
    public void Finition_Demo_TirageAnime()
    {
        var document = TestServices.Serializer.Deserialize(File.ReadAllText(TestServices.DemoPath));

        var finish = Engine().Compute(document, recording: LayoutRecording.Default).Trace!.Tracks[^1];

        // Le tirage d’une forme à un seul lien est montré pas à pas, jusqu’à la disposition gardée (notée).
        var stages = finish.Frames.Select(frame => frame.Stage).ToList();
        Assert.Contains("Forme tirée par ses liens", stages);
        Assert.Contains("Forme rapprochée de ses voisines", stages);
        Assert.True(stages.IndexOf("Forme tirée par ses liens") < stages.IndexOf("Forme rapprochée de ses voisines"));
    }

    [Fact]
    public void Pistes_DepartsAffinagesFinition_CheminRetenu()
    {
        var document = Crossed();
        var result = Engine().Compute(document, recording: LayoutRecording.Default);
        var trace = result.Trace!;

        var starts = trace.Tracks.Where(track => track.Kind == LayoutTrackKind.Start).ToList();
        var refinements = trace.Tracks.Where(track => track.Kind == LayoutTrackKind.Refinement).ToList();
        Assert.Equal(7, starts.Count);
        Assert.Equal("Départ 1 : disposition actuelle", starts[0].Name);
        Assert.Equal("Départ 7 : grille par familles", starts[6].Name);
        Assert.Equal(5, refinements.Count);
        Assert.Equal("Affinage 1 : disposition trouvée, telle quelle", refinements[0].Name);
        Assert.Equal(LayoutTrackKind.Finish, trace.Tracks[^1].Kind);

        Assert.Equal(3, trace.RetainedPath.Count);
        var start = trace.RetainedStart!;
        Assert.All(refinements, refinement => Assert.Equal(start.Id, refinement.ParentId));
        Assert.Equal(trace.RetainedPath[1], trace.Tracks[^1].ParentId);
        Assert.Equal("finition", trace.RetainedPath[2]);

        // Chaque piste : des images, dans l’ordre du calcul, au plus le maximum ; les affinages suivent les départs.
        Assert.All(trace.Tracks, track =>
        {
            Assert.InRange(track.Frames.Count, 1, LayoutRecording.Default.MaximumFramesPerTrack);
            Assert.Equal(track.Frames.Select(frame => frame.Iteration).Order(), track.Frames.Select(frame => frame.Iteration));
            Assert.All(track.Frames, frame => Assert.Equal(document.Nodes.Count, frame.Positions.Count));
        });
        var endOfStarts = starts.Max(track => track.Frames[^1].Iteration);
        Assert.All(refinements, track => Assert.True(track.Frames[0].Iteration >= endOfStarts));
        Assert.Equal("Disposition de départ", starts[0].Frames[0].Stage);
        Assert.Equal(1, starts[0].Frames[0].Cost.Crossings);

        // La dernière image de la finition est le résultat, au décalage d’ensemble près.
        var last = trace.Tracks[^1].Frames[^1];
        Assert.Equal("Résultat", last.Stage);
        Assert.Equal(result.Report!.CrossingsAfter, last.Cost.Crossings);
        var shifts = document.Nodes
            .Select(node => (result.NodePositions[node.Id].X - last.Positions[node.Id].X, result.NodePositions[node.Id].Y - last.Positions[node.Id].Y))
            .Distinct()
            .ToList();
        Assert.Single(shifts);
    }

    [Fact]
    public void DiagrammeDejaCorrect_SeuleLaFinitionEstRetenue()
    {
        var a = Node(0, 0);
        var b = Node(360, 0);
        var document = new DiagramDocument { Nodes = [a, b], Edges = [Edge(a, b)] };

        var trace = Engine().Compute(document, recording: LayoutRecording.Default).Trace!;

        Assert.Equal(["finition"], trace.RetainedPath);
        Assert.Null(trace.RetainedStart);
        Assert.Equal("Disposition actuelle gardée", trace.Tracks[^1].Frames[0].Stage);
        Assert.Equal("Résultat", trace.Tracks[^1].Frames[^1].Stage);
    }
}
