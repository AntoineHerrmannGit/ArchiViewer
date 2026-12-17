using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Layout.Physics.Simulation;

namespace ArchiViewer.Tests.Layout;

/// <summary>Tirage d’une forme par son lien : elle pousse les formes sur son passage, le reste ne bouge pas.</summary>
public sealed class PullSimulationTests
{
    private static readonly PhysicsLayoutOptions Options = new();

    private static DiagramNode Node(double x, double y) => new() { X = x, Y = y, Width = 180, Height = 100 };

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target) => new() { SourceId = source.Id, TargetId = target.Id };

    private static void Run(PullSimulation simulation)
    {
        for (var step = 0; step < Options.LeafPullIterations && !simulation.IsDone; step++)
            simulation.Step();
    }

    [Fact]
    public void FormeLibre_ArriveALEcartVise_LaVoisineNeBougePas()
    {
        var b = Node(0, 0);
        var c = Node(900, 0);
        var model = LayoutModel.Build(new DiagramDocument { Nodes = [b, c], Edges = [Edge(b, c)] });
        var simulation = new PullSimulation(model, Options, 1, 0);

        Run(simulation);

        Assert.InRange(simulation.Gap, Options.LeafTargetGap - 1, Options.LeafTargetGap + 1);
        Assert.Equal((90, 50), (model.CenterX[0], model.CenterY[0]));
        Assert.Empty(simulation.Pushed);
    }

    [Fact]
    public void FormeSurLeChemin_PousseeDeCote_LesAutresNeBougentPas()
    {
        // C est tirée vers B ; O est sur le chemin, un peu au-dessus du lien ; F est loin de tout.
        var b = Node(0, 0);
        var c = Node(1000, 0);
        var o = Node(480, -30);
        var f = Node(0, 800);
        var model = LayoutModel.Build(new DiagramDocument { Nodes = [b, c, o, f], Edges = [Edge(b, c)] });
        var (oy, fx, fy) = (model.CenterY[2], model.CenterX[3], model.CenterY[3]);
        var simulation = new PullSimulation(model, Options, 1, 0);

        Run(simulation);

        Assert.Equal([2], simulation.Pushed);
        Assert.True(model.CenterY[2] < oy, "O s’écarte vers le haut, du côté où elle était");
        Assert.True(simulation.Gap < 300, $"C a passé l’obstacle ({simulation.Gap:F0} px)");
        Assert.Equal((fx, fy), (model.CenterX[3], model.CenterY[3]));
        for (var first = 0; first < 4; first++)
        {
            for (var second = first + 1; second < 4; second++)
                Assert.False(model.GetRect(first).IntersectsWith(model.GetRect(second)), $"{first} chevauche {second}");
        }
    }

    [Fact]
    public void ProfondeurNulle_LObstacleNeBougePas_SansChevauchement()
    {
        // Sans poussée permise, une forme sur le chemin ne bouge pas : la forme tirée la contourne ou s’arrête contre
        // elle, sans jamais la chevaucher.
        var b = Node(0, 0);
        var c = Node(1200, 0);
        var wall = Node(700, 0);
        var model = LayoutModel.Build(new DiagramDocument { Nodes = [b, c, wall], Edges = [Edge(b, c)] });
        var (x, y) = (model.CenterX[2], model.CenterY[2]);
        var simulation = new PullSimulation(model, Options with { LeafPushDepth = 0 }, 1, 0);

        for (var step = 0; step < Options.LeafPullIterations && !simulation.IsDone; step++)
        {
            simulation.Step();
            Assert.False(model.GetRect(1).IntersectsWith(model.GetRect(2)), $"chevauchement au pas {step}");
        }

        Assert.Empty(simulation.Pushed);
        Assert.Equal((x, y), (model.CenterX[2], model.CenterY[2]));
    }

    [Fact]
    public void Tirage_Deterministe()
    {
        static double[] Positions()
        {
            var b = Node(0, 0);
            var c = Node(1000, 0);
            var o = Node(480, -30);
            var model = LayoutModel.Build(new DiagramDocument { Nodes = [b, c, o], Edges = [Edge(b, c)] });
            var simulation = new PullSimulation(model, Options, 1, 0);
            Run(simulation);
            return [.. model.CenterX, .. model.CenterY];
        }

        Assert.Equal(Positions(), Positions());
    }
}
