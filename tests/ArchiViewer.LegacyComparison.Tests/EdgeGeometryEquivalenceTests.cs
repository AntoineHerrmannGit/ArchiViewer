using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Media;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Geometry.Shapes;
using LegacyEdge = Models.Shapes.DiagramEdge;
using LegacyNode = Models.Shapes.DiagramNode;

namespace ArchiViewer.LegacyComparison.Tests;

/// <summary>Les calculs de Geometry doivent donner exactement (au bit près) les résultats de l’ancien code.</summary>
public sealed class EdgeGeometryEquivalenceTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { Converters = { new JsonStringEnumConverter() } };
    private static readonly EdgeShapeBuilder Builder = new(EdgeRouterCatalog.CreateDefault());

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 40; seed++)
            data.Add(seed);
        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void LiensAleatoires_ResultatsIdentiques(int seed)
    {
        var random = new Random(seed);
        var nodes = Enumerable.Range(0, 8).Select(_ => CreateNode(random)).ToList();
        AlignSomeNodes(nodes, random);

        for (var iteration = 0; iteration < 120; iteration++)
        {
            var source = nodes[random.Next(nodes.Count)];
            var targets = PickTargets(random, nodes, source);
            var edge = CreateEdge(random, source, targets);
            AssertEquivalent(edge, source, targets);
        }
    }

    [Theory]
    [InlineData(EdgeRouting.Straight)]
    [InlineData(EdgeRouting.Manhattan)]
    [InlineData(EdgeRouting.Spline)]
    public void CasLimites_ResultatsIdentiques(EdgeRouting routing)
    {
        // Centres confondus, alignements horizontal et vertical, formes adjacentes.
        var a = new DiagramNode { X = 100, Y = 100, Width = 180, Height = 100 };
        var sameCenter = new DiagramNode { X = 140, Y = 120, Width = 100, Height = 60 };
        var right = new DiagramNode { X = 500, Y = 100, Width = 180, Height = 100 };
        var below = new DiagramNode { X = 100, Y = 400, Width = 180, Height = 100 };
        var touching = new DiagramNode { X = 280, Y = 100, Width = 180, Height = 100 };
        foreach (var bends in new[] { 1, 2 })
        {
            foreach (var targets in new List<DiagramNode>[] { [sameCenter], [right], [below], [touching], [right, below], [right, touching, below] })
            {
                var edge = new DiagramEdge { SourceId = a.Id, Routing = routing, ManhattanBendCount = bends, Direction = EdgeDirection.Both };
                edge.SetTargetIds(targets.Select(target => target.Id).ToList());
                AssertEquivalent(edge, a, targets);
            }
        }
    }

    [Theory]
    [InlineData(180, 100)]
    [InlineData(40, 40)]
    [InlineData(10, 300)]
    [InlineData(1, 1)]
    public void Losange_ContourIdentique(double width, double height)
    {
        var expected = (PathGeometry)Legacy.CreateDiamondGeometry(width, height);
        AssertFiguresEqual(expected, [ShapeOutlines.CreateDiamond(width, height)]);
    }

    private static void AssertEquivalent(DiagramEdge edge, DiagramNode source, List<DiagramNode> targets)
    {
        var legacyEdge = ToLegacy<LegacyEdge>(edge);
        var legacySource = ToLegacy<LegacyNode>(source);
        var legacyTargets = targets.Select(ToLegacy<LegacyNode>).ToList();

        var shape = Builder.Build(edge, source, targets);

        AssertFiguresEqual(Legacy.CreateEdgeGeometry(legacyEdge, legacySource, legacyTargets), shape.Figures);

        var (anchor, tangent) = Legacy.GetEdgeLabelAnchor(legacyEdge, legacySource, legacyTargets);
        AssertSame(anchor, shape.LabelAnchor);
        Assert.Equal(tangent.X, shape.LabelTangent.X);
        Assert.Equal(tangent.Y, shape.LabelTangent.Y);
        AssertSame(Legacy.GetEdgeLabelPosition(legacyEdge, legacySource, legacyTargets), shape.LabelCenter);

        var (startArrow, endArrows) = Legacy.ComputeArrows(legacyEdge, legacySource, legacyTargets);
        AssertArrow(startArrow, shape.StartArrow);
        Assert.Equal(endArrows.Count, shape.EndArrows.Count);
        for (var index = 0; index < endArrows.Count; index++)
            AssertArrow(endArrows[index], shape.EndArrows[index]);

        Assert.Equal(edge.StrokeStyle != LineStyle.Transparent && edge.Direction == EdgeDirection.Both, shape.IsStartArrowVisible);
        Assert.Equal(edge.StrokeStyle != LineStyle.Transparent && edge.Direction != EdgeDirection.None, shape.AreEndArrowsVisible);

        if (targets.Count == 1 && edge.Routing != EdgeRouting.Straight)
        {
            Assert.NotNull(shape.EditHandle);
            AssertSame(Legacy.ComputeEditHandle(legacyEdge, legacySource, legacyTargets[0]), shape.EditHandle!.Value);
        }
        else
        {
            Assert.Null(shape.EditHandle);
        }
    }

    private static void AssertFiguresEqual(PathGeometry expected, IReadOnlyList<PathFigure2D> actual)
    {
        Assert.Equal(expected.Figures.Count, actual.Count);
        for (var figureIndex = 0; figureIndex < actual.Count; figureIndex++)
        {
            var expectedFigure = expected.Figures[figureIndex];
            var actualFigure = actual[figureIndex];
            AssertSame(expectedFigure.StartPoint, actualFigure.Start);
            Assert.Equal(expectedFigure.IsClosed, actualFigure.IsClosed);
            Assert.Equal(expectedFigure.Segments.Count, actualFigure.Segments.Count);
            for (var index = 0; index < actualFigure.Segments.Count; index++)
            {
                switch (expectedFigure.Segments[index], actualFigure.Segments[index])
                {
                    case (LineSegment line, LineSegment2D line2D):
                        AssertSame(line.Point, line2D.End);
                        break;
                    case (BezierSegment bezier, CubicBezierSegment2D cubic):
                        AssertSame(bezier.Point1, cubic.Control1);
                        AssertSame(bezier.Point2, cubic.Control2);
                        AssertSame(bezier.Point3, cubic.End);
                        break;
                    case (QuadraticBezierSegment quadratic, QuadraticBezierSegment2D quadratic2D):
                        AssertSame(quadratic.Point1, quadratic2D.Control);
                        AssertSame(quadratic.Point2, quadratic2D.End);
                        break;
                    case var (left, right):
                        Assert.Fail($"Segments différents : {left.GetType().Name} et {right.GetType().Name}.");
                        break;
                }
            }
        }
    }

    private static void AssertArrow(PointCollection expected, ArrowHead actual)
    {
        Assert.Equal(3, expected.Count);
        AssertSame(expected[0], actual.Tip);
        AssertSame(expected[1], actual.BaseLeft);
        AssertSame(expected[2], actual.BaseRight);
    }

    private static void AssertSame(Point expected, Point2D actual)
    {
        Assert.Equal(expected.X, actual.X);
        Assert.Equal(expected.Y, actual.Y);
    }

    private static T ToLegacy<T>(object value) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, value.GetType(), JsonOptions), JsonOptions)!;

    private static DiagramNode CreateNode(Random random) => new()
    {
        X = Math.Round(random.NextDouble() * 1500, random.Next(3)),
        Y = Math.Round(random.NextDouble() * 1000, random.Next(3)),
        Width = 20 + Math.Round(random.NextDouble() * 250, random.Next(2)),
        Height = 20 + Math.Round(random.NextDouble() * 150, random.Next(2))
    };

    private static void AlignSomeNodes(List<DiagramNode> nodes, Random random)
    {
        // Centres alignés pour exercer les cas dx = 0 ou dy = 0.
        nodes[1].Y = nodes[0].Y + nodes[0].Height / 2 - nodes[1].Height / 2;
        nodes[2].X = nodes[0].X + nodes[0].Width / 2 - nodes[2].Width / 2;
        nodes[3].X = nodes[4].X;
        nodes[3].Y = nodes[4].Y;
        nodes[3].Width = nodes[4].Width;
        nodes[3].Height = nodes[4].Height;
        _ = random;
    }

    private static List<DiagramNode> PickTargets(Random random, List<DiagramNode> nodes, DiagramNode source)
    {
        var count = random.Next(4) == 0 ? random.Next(2, 5) : 1;
        if (count == 1)
            return [nodes[random.Next(nodes.Count)]];

        return nodes.Where(node => node.Id != source.Id).OrderBy(_ => random.Next()).Take(count).ToList();
    }

    private static double? MaybeOffset(Random random) =>
        random.Next(3) == 0 ? null : Math.Round((random.NextDouble() - 0.5) * 400, random.Next(3));

    private static DiagramEdge CreateEdge(Random random, DiagramNode source, List<DiagramNode> targets)
    {
        var edge = new DiagramEdge
        {
            SourceId = source.Id,
            Routing = (EdgeRouting)random.Next(3),
            Direction = (EdgeDirection)random.Next(3),
            StrokeStyle = (LineStyle)random.Next(6),
            ManhattanBendCount = random.Next(1, 3),
            LabelOffsetAlong = Math.Round((random.NextDouble() - 0.5) * 96, 2),
            LabelOffsetPerpendicular = Math.Round((random.NextDouble() - 0.5) * 48, 2)
        };
        edge.SetTargetIds(targets.Select(target => target.Id).ToList());
        if (MaybeOffset(random) is { } mx) { edge.ManhattanPointOffsetX = mx; edge.ManhattanPointOffsetY = MaybeOffset(random) ?? 0; }
        switch (random.Next(3))
        {
            case 0:
                edge.SplinePointOffsetX = MaybeOffset(random) ?? 0;
                edge.SplinePointOffsetY = MaybeOffset(random) ?? 0;
                break;
            case 1:
                if (MaybeOffset(random) is { } c1) { edge.Control1OffsetX = c1; edge.Control1OffsetY = MaybeOffset(random) ?? 0; }
                if (MaybeOffset(random) is { } c2) { edge.Control2OffsetX = c2; edge.Control2OffsetY = MaybeOffset(random) ?? 0; }
                break;
        }
        return edge;
    }
}
