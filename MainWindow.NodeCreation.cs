using ArchiViewer.Colors;
using ArchiViewer.Fillings;
using ArchiViewer.Shapes;
using Models.Shapes;

namespace ArchiViewer;

public partial class MainWindow
{
    private void AddNode(DiagramShapeKind shape)
    {
        if (_selectedEdge is not null)
        {
            _selectedEdge = null;
            UpdateEdgeSelection();
        }

        var viewportCenter = GetViewportCenterInCanvasCoordinates();
        var offset = _document.Nodes.Count % 6 * 35;
        var node = new DiagramNode
        {
            Shape = shape,
            LayerOrder = GetFrontLayerOrder(),
            Title = shape switch
            {
                DiagramShapeKind.Ellipse => "Étape",
                DiagramShapeKind.Diamond => "Décision",
                DiagramShapeKind.Text => "Texte",
                _ => "Nouvelle forme"
            },
            Height = shape == DiagramShapeKind.Text ? 24 : 100,
            BorderStyle = shape == DiagramShapeKind.Text ? LineStyle.Transparent : LineStyle.Solid,
            BorderColor = shape == DiagramShapeKind.Text ? ColorEnum.Transparent : ColorEnum.Blue
        };
        if (shape == DiagramShapeKind.Text)
            UpdateTextNodeHeight(node);
        node.X = Math.Clamp(viewportCenter.X - node.Width / 2 + offset, 0, DiagramCanvas.Width - node.Width);
        node.Y = Math.Clamp(viewportCenter.Y - node.Height / 2 + offset, 0, DiagramCanvas.Height - node.Height);
        _document.Nodes.Add(node);
        _nodesById.Add(node.Id, node);
        _edgesByNodeId.Add(node.Id, []);
        var element = CreateNodeControl(node);
        DiagramCanvas.Children.Add(element);
        _nodeElements.Add(node.Id, element);
        MarkDirty();
        SelectNode(node);
        StatusText.Text = "Forme ajoutée";
    }
}
