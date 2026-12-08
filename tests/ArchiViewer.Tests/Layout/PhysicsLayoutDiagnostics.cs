using System.Diagnostics;
using System.Globalization;
using System.Text;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Geometry;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Paths;
using ArchiViewer.Layout.Physics;
using ArchiViewer.Layout.Physics.Evaluation;
using ArchiViewer.Layout.Physics.Model;
using ArchiViewer.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace ArchiViewer.Tests.Layout;

/// <summary>Diagnostic manuel : écrit un SVG avant/après si ARCHIVIEWER_LAYOUT_SVG désigne un dossier.</summary>
public sealed class PhysicsLayoutDiagnostics(ITestOutputHelper output)
{
    [Fact]
    public void Diagnostic_Demo()
    {
        var folder = Environment.GetEnvironmentVariable("ARCHIVIEWER_LAYOUT_SVG");
        if (string.IsNullOrEmpty(folder))
            return;
        var builder = new ServiceCollection().AddArchiViewerGeometry().BuildServiceProvider().GetRequiredService<IEdgeShapeBuilder>();
        var document = TestServices.Serializer.Deserialize(File.ReadAllText(TestServices.DemoPath));
        var before = LayoutModel.Build(document);
        output.WriteLine($"avant : {new LayoutEvaluator(before, builder, new PhysicsLayoutOptions()).Evaluate()}");
        var watch = Stopwatch.StartNew();
        var result = new PhysicsLayoutEngine(builder).Compute(document);
        output.WriteLine($"{watch.ElapsedMilliseconds} ms : {result.Report}");
        File.WriteAllText(Path.Combine(folder, "avant.svg"), Svg(document, builder));
        var after = document.Clone();
        foreach (var node in after.Nodes)
        {
            if (result.NodePositions.TryGetValue(node.Id, out var p)) { node.X = p.X; node.Y = p.Y; }
        }
        foreach (var edge in after.Edges) edge.ClearRouteOffsets();
        var model = LayoutModel.Build(after);
        output.WriteLine($"après : {new LayoutEvaluator(model, builder, new PhysicsLayoutOptions()).Evaluate()}");
        File.WriteAllText(Path.Combine(folder, "apres.svg"), Svg(after, builder));
    }

    [Fact]
    public void Diagnostic_Reglages()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ARCHIVIEWER_LAYOUT_SVG")))
            return;
        var builder = new ServiceCollection().AddArchiViewerGeometry().BuildServiceProvider().GetRequiredService<IEdgeShapeBuilder>();
        var document = TestServices.Serializer.Deserialize(File.ReadAllText(TestServices.DemoPath));
        var variants = new (string, PhysicsLayoutOptions)[]
        {
            ("défaut", new()),
            ("swap sans relaxation", new() { SwapRelaxationIterations = 0 }),
            ("swap relax 10", new() { SwapRelaxationIterations = 10 }),
            ("L0=200 m=60", new() { LinkRestLength = 200, Margin = 60 }),
            ("sans familles", new() { BlockStiffness = 0, BlockSpreadWeight = 0 }),
            ("budget 400", new() { MaximumSwapEvaluations = 400 }),
            ("rounds 8", new() { Rounds = 8 }),
        };
        foreach (var (name, options) in variants)
        {
            var watch = Stopwatch.StartNew();
            var result = new PhysicsLayoutEngine(builder, options).Compute(document.Clone());
            var moved = document.Nodes.Where(n => result.NodePositions.ContainsKey(n.Id))
                .Select(n => Math.Sqrt(Math.Pow(result.NodePositions[n.Id].X - n.X, 2) + Math.Pow(result.NodePositions[n.Id].Y - n.Y, 2))).DefaultIfEmpty().Average();
            output.WriteLine($"{name} : {watch.ElapsedMilliseconds} ms, {result.Report}, déplacement moyen {moved:F0}");
        }
    }

    private static string Svg(DiagramDocument document, IEdgeShapeBuilder builder)
    {
        static string F(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);
        var minX = document.Nodes.Min(n => n.X) - 40; var minY = document.Nodes.Min(n => n.Y) - 40;
        var maxX = document.Nodes.Max(n => n.X + n.Width) + 40; var maxY = document.Nodes.Max(n => n.Y + n.Height) + 40;
        var svg = new StringBuilder($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='{F(minX)} {F(minY)} {F(maxX - minX)} {F(maxY - minY)}' width='{F(maxX - minX)}' height='{F(maxY - minY)}' style='background:white;font-family:Segoe UI;font-size:12px'>");
        var nodes = document.Nodes.ToDictionary(n => n.Id);
        foreach (var edge in document.Edges)
        {
            var shape = builder.Build(edge, nodes[edge.SourceId], edge.GetTargetIds().Select(id => nodes[id]).ToArray());
            foreach (var figure in shape.Figures)
            {
                var d = new StringBuilder($"M{F(figure.Start.X)},{F(figure.Start.Y)}");
                foreach (var s in figure.Segments)
                    d.Append(s switch
                    {
                        CubicBezierSegment2D c => $" C{F(c.Control1.X)},{F(c.Control1.Y)} {F(c.Control2.X)},{F(c.Control2.Y)} {F(c.End.X)},{F(c.End.Y)}",
                        QuadraticBezierSegment2D q => $" Q{F(q.Control.X)},{F(q.Control.Y)} {F(q.End.X)},{F(q.End.Y)}",
                        _ => $" L{F(s.End.X)},{F(s.End.Y)}"
                    });
                svg.Append($"<path d='{d}' fill='none' stroke='#555' stroke-width='2'/>");
            }
        }
        foreach (var n in document.Nodes)
        {
            var fill = n.IsText ? "none" : n.GroupId is null ? "#dbeafe" : "#fde68a";
            var dash = n.IsText ? " stroke-dasharray='3,3'" : "";
            svg.Append(n.Shape switch
            {
                DiagramShapeKind.Ellipse => $"<ellipse cx='{F(n.X + n.Width / 2)}' cy='{F(n.Y + n.Height / 2)}' rx='{F(n.Width / 2)}' ry='{F(n.Height / 2)}' fill='{fill}' fill-opacity='0.85' stroke='#1e3a8a'/>",
                DiagramShapeKind.Diamond => $"<polygon points='{F(n.X + n.Width / 2)},{F(n.Y)} {F(n.X + n.Width)},{F(n.Y + n.Height / 2)} {F(n.X + n.Width / 2)},{F(n.Y + n.Height)} {F(n.X)},{F(n.Y + n.Height / 2)}' fill='{fill}' fill-opacity='0.85' stroke='#1e3a8a'/>",
                _ => $"<rect x='{F(n.X)}' y='{F(n.Y)}' width='{F(n.Width)}' height='{F(n.Height)}' rx='8' fill='{fill}' fill-opacity='0.85' stroke='#1e3a8a'{dash}/>"
            });
            svg.Append($"<text x='{F(n.X + n.Width / 2)}' y='{F(n.Y + n.Height / 2)}' text-anchor='middle'>{System.Security.SecurityElement.Escape(n.Title.Split('\n')[0])}</text>");
        }
        return svg.Append("</svg>").ToString();
    }
}
