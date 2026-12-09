using ArchiViewer.Domain.Diagrams;

namespace ArchiViewer.Tests.Analysis;

/// <summary>Vérifications communes sur les diagrammes produits par une analyse.</summary>
public static class DiagramAssert
{
    public static void NoOverlap(DiagramDocument document)
    {
        var nodes = document.Nodes;
        for (var i = 0; i < nodes.Count; i++)
        {
            for (var j = i + 1; j < nodes.Count; j++)
            {
                var (a, b) = (nodes[i], nodes[j]);
                var overlap = a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
                Assert.False(overlap, $"{a.Title} chevauche {b.Title}");
            }
        }
    }
}
