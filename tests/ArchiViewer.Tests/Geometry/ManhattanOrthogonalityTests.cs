using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing.Routes;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Tests.Geometry;

/// <summary>
/// Un lien Manhattan n’a que des segments horizontaux et verticaux, quelles que soient la position des formes,
/// l’écartement des liens, les déplacements de formes et les poignées déplacées.
/// </summary>
public sealed class ManhattanOrthogonalityTests
{
    private static readonly EdgeShapeBuilder Builder = new(EdgeRouterCatalog.CreateDefault());

    private static readonly double[] Offsets = [-400, -230, -150, -95, -60, -20, 0, 15, 45, 90, 140, 260, 420];

    private static DiagramNode Node(double x, double y, double width = 120, double height = 60) =>
        new() { X = x, Y = y, Width = width, Height = height };

    private static DiagramEdge Edge(DiagramNode source, DiagramNode target) =>
        new() { SourceId = source.Id, TargetId = target.Id, Routing = EdgeRouting.Manhattan };

    private static IEnumerable<DiagramNode> Targets()
    {
        foreach (var dx in Offsets)
        {
            foreach (var dy in Offsets)
            {
                yield return Node(500 + dx, 500 + dy);
                yield return Node(500 + dx, 500 + dy, 40, 160);
                yield return Node(500 + dx, 500 + dy, 260, 30);
            }
        }
    }

    private static void AssertOrthogonal(EdgeShape shape, string context)
    {
        var points = PathFlattening.Flatten(shape.Figure);
        for (var index = 1; index < points.Count; index++)
        {
            var (from, to) = (points[index - 1], points[index]);
            Assert.True(
                Math.Abs(from.X - to.X) < 0.01 || Math.Abs(from.Y - to.Y) < 0.01,
                $"{context} : segment oblique de {from} à {to}");
        }
    }

    [Fact]
    public void TraceAutomatique_ToujoursOrthogonal()
    {
        var source = Node(500, 500);
        foreach (var target in Targets())
            AssertOrthogonal(Builder.Build(Edge(source, target), source, target), $"cible en ({target.X}, {target.Y})");
    }

    [Fact]
    public void LiensEcartes_ToujoursOrthogonaux()
    {
        var source = Node(500, 500);
        foreach (var target in Targets())
        {
            var other = Node(target.X + 30, target.Y + 200);
            var shapes = Builder.BuildAll(
            [
                new EdgeLink(Edge(source, target), source, target),
                new EdgeLink(Edge(source, other), source, other),
                new EdgeLink(Edge(other, target), other, target),
            ]);
            foreach (var shape in shapes.OfType<EdgeShape>())
                AssertOrthogonal(shape, $"cible en ({target.X}, {target.Y})");
        }
    }

    [Fact]
    public void FormeDeplacee_ToujoursOrthogonal()
    {
        foreach (var start in Targets())
        {
            var source = Node(500, 500);
            var target = Node(start.X, start.Y, start.Width, start.Height);
            var frozen = WaypointMove.Automatic(source, target);
            foreach (var (dx, dy) in Offsets.SelectMany(dx => Offsets.Select(dy => (dx, dy))).Where((_, index) => index % 7 == 0))
            {
                (target.X, target.Y) = (Math.Max(0, start.X + dx), Math.Max(0, start.Y + dy));
                var edge = Edge(source, target);
                edge.Waypoints = WaypointMove.Apply(EdgeRouting.Manhattan, frozen, source, target, false, true, new Vector2D(dx, dy));
                AssertOrthogonal(Builder.Build(edge, source, target), $"cible de ({start.X}, {start.Y}) décalée de ({dx}, {dy})");
            }
        }
    }

    [Fact]
    public void PoigneeDeplacee_ToujoursOrthogonal()
    {
        var source = Node(500, 500);
        foreach (var target in Targets())
        {
            var edge = Edge(source, target);
            var handles = Builder.Build(edge, source, target).EditHandles;
            foreach (var handle in handles)
            {
                foreach (var offset in Offsets)
                {
                    var moved = Builder.DragEditHandle(edge, source, target, handle.Index, handle.Position + new Vector2D(offset, offset));
                    Assert.NotNull(moved);
                    var dragged = Edge(source, target);
                    dragged.Waypoints = moved.Select(point => new DiagramPoint(point.X, point.Y)).ToList();
                    AssertOrthogonal(Builder.Build(dragged, source, target), $"cible en ({target.X}, {target.Y}), poignée {handle.Index}");
                }
            }
        }
    }
}
