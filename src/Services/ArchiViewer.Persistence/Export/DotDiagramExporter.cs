using System.Globalization;
using System.Text;
using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Persistence.Export;

/// <summary>Export Graphviz DOT : positions fixes (neato), styles et couleurs des formes et des liens.</summary>
public sealed class DotDiagramExporter : IDiagramExporter
{
    public string Id => "dot";
    public string FormatName => "DOT";
    public string FileFilter => "Graphviz DOT (*.dot)|*.dot";
    public string DefaultExtension => ".dot";
    public int Order => 10;

    public string Export(DiagramDocument document)
    {
        var builder = new StringBuilder();
        builder.AppendLine("digraph ArchiViewer {");
        builder.AppendLine("  graph [layout=neato, bgcolor=\"transparent\", overlap=false, splines=true];");
        builder.AppendLine("  node [style=\"filled\", fontname=\"Segoe UI\", fontsize=11, penwidth=2, margin=\"0.16,0.10\"];");
        builder.AppendLine("  edge [fontname=\"Segoe UI\", fontsize=9, color=\"#64748B\", arrowsize=0.8];");

        foreach (var node in document.Nodes)
        {
            var isTextNode = node.Shape == DiagramShapeKind.Text;
            var shape = node.Shape switch
            {
                DiagramShapeKind.Ellipse => "ellipse",
                DiagramShapeKind.Diamond => "diamond",
                DiagramShapeKind.Text => "plaintext",
                _ => "box"
            };
            var isTransparentFill = node.FillColor == ColorEnum.Transparent;
            var fill = isTextNode || isTransparentFill ? "transparent" : node.FillColor.ToHex();
            var border = isTextNode || node.BorderStyle == LineStyle.Transparent
                ? "transparent"
                : node.BorderColor.ToHex();
            var fontColor = (node.TextColor ?? ColorEnum.Graphite500).ToHex();
            var fillStyle = node.Filling switch
            {
                FillingStyle.Striped => "striped",
                _ => "filled"
            };
            var nodeStyles = new List<string>();
            if (!isTextNode)
            {
                nodeStyles.Add(fillStyle);
                var borderStyle = GetDotLineStyle(node.BorderStyle);
                if (borderStyle is not null)
                    nodeStyles.Add(borderStyle);
            }
            builder.Append("  \"").Append(node.Id).Append("\" [label=\"")
                .Append(Escape(node.Title)).Append("\", shape=").Append(shape)
                .Append(", fillcolor=\"").Append(fill).Append("\", color=\"").Append(border)
                .Append("\", fontcolor=\"").Append(fontColor)
                .Append("\", penwidth=").Append(Math.Max(1, node.BorderThickness));
            if (nodeStyles.Count > 0)
                builder.Append(", style=\"").Append(string.Join(",", nodeStyles)).Append("\"");
            builder.Append(", fixedsize=true, width=").Append((node.Width / 96d).ToString("0.##", CultureInfo.InvariantCulture))
                .Append(", height=").Append((node.Height / 96d).ToString("0.##", CultureInfo.InvariantCulture))
                .Append(", pos=\"").Append((node.X * 0.75).ToString("0.##", CultureInfo.InvariantCulture))
                .Append(",-").Append((node.Y * 0.75).ToString("0.##", CultureInfo.InvariantCulture)).Append("!\"")
                .AppendLine("];");
        }

        foreach (var edge in document.Edges)
        {
            var sourceExists = document.Nodes.Any(node => node.Id == edge.SourceId);
            if (sourceExists)
            {
                foreach (var targetId in edge.GetTargetIds())
                {
                    if (!document.Nodes.Any(node => node.Id == targetId))
                        continue;

                    var color = edge.StrokeStyle == LineStyle.Transparent ? "transparent" : edge.StrokeColor.ToHex();
                    builder.Append("  \"").Append(edge.SourceId).Append("\" -> \"")
                        .Append(targetId).Append("\"");
                    builder.Append(" [dir=").Append(edge.Direction switch
                    {
                        EdgeDirection.None => "none",
                        EdgeDirection.Both => "both",
                        _ => "forward"
                    })
                    .Append(", color=\"").Append(color).Append("\"")
                    .Append(", archiviewer_routing=\"").Append(edge.Routing.ToString().ToLowerInvariant()).Append("\"");
                    var lineStyle = GetDotLineStyle(edge.StrokeStyle);
                    if (lineStyle is not null)
                        builder.Append(", style=\"").Append(lineStyle).Append("\"");
                    if (!string.IsNullOrWhiteSpace(edge.Label))
                        builder.Append(", label=\"").Append(Escape(edge.Label)).Append("\"");
                    builder.AppendLine("];");
                }
            }
        }

        builder.AppendLine("}");
        return builder.ToString();
    }

    private static string? GetDotLineStyle(LineStyle lineStyle) => lineStyle switch
    {
        LineStyle.ShortDashed or LineStyle.Dashed or LineStyle.LongDashed => "dashed",
        LineStyle.Dotted => "dotted",
        _ => null
    };

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);
}
