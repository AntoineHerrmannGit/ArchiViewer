using ArchiViewer.Services;
using System.Windows;

namespace ArchiViewer;

public partial class MainWindow
{
    private void OptimizeDiagram_Click(object sender, RoutedEventArgs e)
    {
        if (_document.Nodes.Count < 2)
        {
            StatusText.Text = "Ajoutez au moins deux formes pour optimiser le diagramme";
            return;
        }

        if (_editingTitleInput is not null)
            FinishTitleEdit(commit: true);

        var positions = new DiagramLayoutOptimizer().Optimize(_document);
        foreach (var node in _document.Nodes)
        {
            if (!positions.TryGetValue(node.Id, out var position))
                continue;

            node.X = position.X;
            node.Y = position.Y;
        }

        foreach (var edge in _document.Edges)
        {
            edge.Control1OffsetX = null;
            edge.Control1OffsetY = null;
            edge.Control2OffsetX = null;
            edge.Control2OffsetY = null;
            edge.SplinePointOffsetX = null;
            edge.SplinePointOffsetY = null;
            edge.ManhattanPointOffsetX = null;
            edge.ManhattanPointOffsetY = null;
        }

        EnsureCanvasMarginsForNodes();
        UpdateNodeControls(_document.Nodes);
        foreach (var edge in _document.Edges)
            UpdateEdgeControl(edge);
        UpdateEdgeSelection();
        RefreshSelectionVisuals();
        MarkDirty();
        RecenterDiagram();
        StatusText.Text = "Diagramme optimisé — Ctrl+Z permet d’annuler";
    }
}
