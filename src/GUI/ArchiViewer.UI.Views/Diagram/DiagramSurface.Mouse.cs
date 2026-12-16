using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Shapes;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.UI.Views.Menus;
using ArchiViewer.UI.Views.Rendering;

namespace ArchiViewer.UI.Views.Diagram;

public partial class DiagramSurface
{
    // ----- Souris -----

    private Point2D PointerPosition(MouseEventArgs e) => e.GetPosition(Host).ToPoint2D();

    private void Host_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Diagram is not { } diagram)
            return;

        var position = PointerPosition(e);
        _lastPointerPosition = e.GetPosition(Host);
        var capture = false;
        if (e.OriginalSource is Rectangle { Tag: bool isSource } square && _endHandles.Contains(square) &&
            diagram.Selection.EdgeId is { } endEdge)
        {
            capture = diagram.PointerDownOnEdgeEnd(endEdge, isSource, position);
        }
        else if (e.OriginalSource is Ellipse { Tag: int handle } ellipse && _editHandles.Contains(ellipse) &&
            diagram.Selection.EdgeId is { } handleEdge)
        {
            capture = diagram.PointerDownOnEditHandle(handleEdge, handle, position);
        }
        else if (FindAncestor<NodeElement>(e.OriginalSource) is { Node: { } node })
        {
            capture = diagram.PointerDownOnNode(node.Id, position,
                (Keyboard.Modifiers & ModifierKeys.Control) != 0, e.ClickCount);
        }
        else if (FindAncestor<EdgeElement>(e.OriginalSource) is { Edge: { } edge } edgeElement)
        {
            if (edgeElement.IsLabel(e.OriginalSource))
                capture = diagram.PointerDownOnEdgeLabel(edge.Id, position);
            else
                diagram.PointerDownOnEdge(edge.Id);
        }
        else if (ReferenceEquals(e.OriginalSource, _itemsCanvas))
        {
            capture = diagram.PointerDownOnCanvas(position);
        }
        else
        {
            return;
        }

        if (capture)
            Host.CaptureMouse();
        e.Handled = true;
    }

    private void Host_MouseMove(object sender, MouseEventArgs e)
    {
        if (Diagram is { IsGestureActive: false } hovered && e.LeftButton == MouseButtonState.Released)
        {
            hovered.PointerHover(PointerPosition(e));
            return;
        }
        if (Diagram is not { IsGestureActive: true } diagram || e.LeftButton != MouseButtonState.Pressed)
            return;

        _lastPointerPosition = e.GetPosition(Host);
        diagram.PointerMove(PointerPosition(e));
        UpdateMarquee();
        e.Handled = true;
    }

    private void Host_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (Diagram is not { IsGestureActive: true } diagram)
            return;

        diagram.PointerUp(PointerPosition(e));
        UpdateMarquee();
        if (Host.IsMouseCaptured)
            Host.ReleaseMouseCapture();
        e.Handled = true;
    }

    /// <summary>Capture perdue (fenêtre désactivée…) : le geste se termine là où il en était.</summary>
    private void Host_LostMouseCapture(object sender, MouseEventArgs e)
    {
        if (Diagram is not { IsGestureActive: true } diagram)
            return;

        diagram.PointerUp(_lastPointerPosition.ToPoint2D());
        UpdateMarquee();
    }

    private void Host_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (Diagram is not { } diagram)
            return;
        if (diagram.IsViewOnly)
        {
            e.Handled = true;
            return;
        }

        var items = FindAncestor<NodeElement>(e.OriginalSource) is { Node: { } node }
            ? diagram.OpenNodeContextMenu(node.Id)
            : FindAncestor<EdgeElement>(e.OriginalSource) is { Edge: { } edge } element && element.IsStroke(e.OriginalSource)
                ? diagram.OpenEdgeContextMenu(edge.Id)
                : null;
        if (items is not { Count: > 0 })
            return;

        var menu = ContextMenuFactory.Create(items);
        menu.PlacementTarget = (UIElement)e.OriginalSource;
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
        e.Handled = true;
    }
}
