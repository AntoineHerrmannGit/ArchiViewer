using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ArchiViewer;

public partial class MainWindow
{
    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        _selectedEdge = null;
        UpdateEdgeSelection();
        UpdateSelection();
        _connectionSource = null;
        _connectionMode = true;
        ConnectButton.Background = GetThemeBrush("ThemeSidebarButtonActiveBrush");
        StatusText.Text = "Cliquez sur la forme source, puis sur la forme cible";
        UpdateInteractionModeVisuals();
    }

    private static T GetSelectedEnum<T>(ComboBox comboBox, T fallback) where T : struct, Enum
    {
        if (comboBox.SelectedItem is ComboBoxItem { Tag: string value } &&
            Enum.TryParse<T>(value, out var selected) && Enum.IsDefined(selected))
            return selected;
        return fallback;
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e) => SetZoom(_zoom + 0.1);
    private void ZoomOut_Click(object sender, RoutedEventArgs e) => SetZoom(_zoom - 0.1);
    private void ResetZoom_Click(object sender, RoutedEventArgs e)
    {
        var viewportCenter = GetViewportCenterInCanvasCoordinates();
        SetZoom(1);
        DiagramScrollViewer.UpdateLayout();

        var viewportWidth = DiagramScrollViewer.ViewportWidth / _zoom;
        var viewportHeight = DiagramScrollViewer.ViewportHeight / _zoom;
        var contentRight = _document.Nodes.Count == 0
            ? 0
            : _document.Nodes.Max(node => node.X + node.Width) + CanvasExpansionThreshold;
        var contentBottom = _document.Nodes.Count == 0
            ? 0
            : _document.Nodes.Max(node => node.Y + node.Height) + CanvasExpansionThreshold;
        var width = Math.Max(viewportCenter.X + viewportWidth / 2, contentRight);
        var height = Math.Max(viewportCenter.Y + viewportHeight / 2, contentBottom);

        _isExpandingCanvas = true;
        try
        {
            DiagramCanvas.Width = Math.Max(viewportWidth, width);
            DiagramCanvas.Height = Math.Max(viewportHeight, height);
            DiagramScrollViewer.UpdateLayout();
            DiagramScrollViewer.ScrollToHorizontalOffset(
                Math.Max(0, viewportCenter.X * _zoom - DiagramScrollViewer.ViewportWidth / 2));
            DiagramScrollViewer.ScrollToVerticalOffset(
                Math.Max(0, viewportCenter.Y * _zoom - DiagramScrollViewer.ViewportHeight / 2));
            DiagramScrollViewer.UpdateLayout();
        }
        finally
        {
            _isExpandingCanvas = false;
        }
    }

    private void Recenter_Click(object sender, RoutedEventArgs e) => RecenterDiagram();

    private void InteractionMode_Click(object sender, RoutedEventArgs e)
    {
        _isHandMode = !_isHandMode;
        UpdateInteractionModeVisuals();
    }

    private void UpdateInteractionModeVisuals()
    {
        InteractionModeButton.Content = _isHandMode ? "✋" : "↖";
        InteractionModeButton.ToolTip = _isHandMode
            ? "Glisser pour déplacer le diagramme; cliquer pour basculer en mode sélection"
            : "Cliquer pour basculer en mode déplacement du diagramme";
        var cursor = _connectionMode
            ? Cursors.Cross
            : _isHandMode ? Cursors.Hand : Cursors.Arrow;
        DiagramCanvas.Cursor = cursor;
        foreach (var element in _nodeElements.Values)
            element.Cursor = _connectionMode
                ? Cursors.Cross
                : _isHandMode ? Cursors.Hand : Cursors.SizeAll;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Loaded,
            new Action(() =>
            {
                DiagramScrollViewer.UpdateLayout();
                RecenterDiagram();
                _canvasNavigationReady = true;
            }));
    }

    private Point GetViewportCenterInCanvasCoordinates() =>
        new(
            (DiagramScrollViewer.HorizontalOffset + DiagramScrollViewer.ViewportWidth / 2) / _zoom,
            (DiagramScrollViewer.VerticalOffset + DiagramScrollViewer.ViewportHeight / 2) / _zoom);

    private void RecenterDiagram()
    {
        EnsureCanvasMarginsForNodes();
        var centerX = DiagramCanvas.Width / 2;
        var centerY = DiagramCanvas.Height / 2;
        if (_document.Nodes.Count > 0)
        {
            centerX = _document.Nodes.Average(node => node.X + node.Width / 2);
            centerY = _document.Nodes.Average(node => node.Y + node.Height / 2);
        }

        DiagramScrollViewer.ScrollToHorizontalOffset(
            Math.Max(0, centerX * _zoom - DiagramScrollViewer.ViewportWidth / 2));
        DiagramScrollViewer.ScrollToVerticalOffset(
            Math.Max(0, centerY * _zoom - DiagramScrollViewer.ViewportHeight / 2));
    }

    private void EnsureCanvasMarginsForNodes()
    {
        if (_document.Nodes.Count == 0)
            return;

        var marginX = DiagramScrollViewer.ViewportWidth / (2 * _zoom) + CanvasExpansionThreshold;
        var marginY = DiagramScrollViewer.ViewportHeight / (2 * _zoom) + CanvasExpansionThreshold;
        var minX = _document.Nodes.Min(node => node.X);
        var minY = _document.Nodes.Min(node => node.Y);
        var maxX = _document.Nodes.Max(node => node.X + node.Width);
        var maxY = _document.Nodes.Max(node => node.Y + node.Height);
        var prependX = minX < marginX
            ? Math.Ceiling((marginX - minX) / CanvasGrowthWidth) * CanvasGrowthWidth
            : 0;
        var prependY = minY < marginY
            ? Math.Ceiling((marginY - minY) / CanvasGrowthHeight) * CanvasGrowthHeight
            : 0;
        var appendX = Math.Max(0, Math.Ceiling(
            (maxX + marginX - DiagramCanvas.Width) / CanvasGrowthWidth) * CanvasGrowthWidth);
        var appendY = Math.Max(0, Math.Ceiling(
            (maxY + marginY - DiagramCanvas.Height) / CanvasGrowthHeight) * CanvasGrowthHeight);

        if (prependX == 0 && prependY == 0 && appendX == 0 && appendY == 0)
            return;

        _isExpandingCanvas = true;
        try
        {
            DiagramCanvas.Width += prependX + appendX;
            DiagramCanvas.Height += prependY + appendY;
            TranslateDiagram(prependX, prependY);
            DiagramScrollViewer.UpdateLayout();
        }
        finally
        {
            _isExpandingCanvas = false;
        }
    }

    private void DiagramScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (!_canvasNavigationReady || _isExpandingCanvas ||
            e.HorizontalChange == 0 && e.VerticalChange == 0)
            return;

        var thresholdX = Math.Min(CanvasExpansionThreshold * _zoom, e.ViewportWidth / 3);
        var thresholdY = Math.Min(CanvasExpansionThreshold * _zoom, e.ViewportHeight / 3);
        var prependX = e.HorizontalChange != 0 && e.HorizontalOffset <= thresholdX;
        var prependY = e.VerticalChange != 0 && e.VerticalOffset <= thresholdY;
        var appendX = e.HorizontalChange != 0 &&
                      e.ExtentWidth - e.HorizontalOffset - e.ViewportWidth <= thresholdX;
        var appendY = e.VerticalChange != 0 &&
                      e.ExtentHeight - e.VerticalOffset - e.ViewportHeight <= thresholdY;

        if (!prependX && !prependY && !appendX && !appendY)
            return;

        var horizontalOffset = e.HorizontalOffset;
        var verticalOffset = e.VerticalOffset;
        var shiftX = prependX ? CanvasGrowthWidth : 0;
        var shiftY = prependY ? CanvasGrowthHeight : 0;

        _isExpandingCanvas = true;
        try
        {
            DiagramCanvas.Width += shiftX + (appendX ? CanvasGrowthWidth : 0);
            DiagramCanvas.Height += shiftY + (appendY ? CanvasGrowthHeight : 0);
            TranslateDiagram(shiftX, shiftY);
            DiagramScrollViewer.UpdateLayout();
            DiagramScrollViewer.ScrollToHorizontalOffset(horizontalOffset + shiftX * _zoom);
            DiagramScrollViewer.ScrollToVerticalOffset(verticalOffset + shiftY * _zoom);
            DiagramScrollViewer.UpdateLayout();
        }
        finally
        {
            _isExpandingCanvas = false;
        }
    }

    private void TranslateDiagram(double offsetX, double offsetY)
    {
        if (offsetX == 0 && offsetY == 0)
            return;

        foreach (var node in _document.Nodes)
        {
            node.X += offsetX;
            node.Y += offsetY;
            if (!_nodeElements.TryGetValue(node.Id, out var element))
                continue;

            Canvas.SetLeft(element, node.X);
            Canvas.SetTop(element, node.Y);
        }

        foreach (var nodeId in _dragStartPositions.Keys.ToArray())
        {
            var start = _dragStartPositions[nodeId];
            _dragStartPositions[nodeId] = new Point(start.X + offsetX, start.Y + offsetY);
        }
        _dragStart = new Point(_dragStart.X + offsetX, _dragStart.Y + offsetY);
        _marqueeStart = new Point(_marqueeStart.X + offsetX, _marqueeStart.Y + offsetY);
        _controlDragStart = new Point(_controlDragStart.X + offsetX, _controlDragStart.Y + offsetY);
        if (_marqueeRectangle is not null)
        {
            var left = Canvas.GetLeft(_marqueeRectangle);
            var top = Canvas.GetTop(_marqueeRectangle);
            Canvas.SetLeft(_marqueeRectangle, (double.IsFinite(left) ? left : 0) + offsetX);
            Canvas.SetTop(_marqueeRectangle, (double.IsFinite(top) ? top : 0) + offsetY);
        }

        foreach (var edge in _document.Edges)
            UpdateEdgeControl(edge);
    }

    private void Canvas_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            ZoomAt(_zoom + (e.Delta > 0 ? 0.1 : -0.1), e.GetPosition(DiagramScrollViewer));
            e.Handled = true;
        }
        else if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
        {
            var scrollDistance = SystemParameters.WheelScrollLines > 0
                ? SystemParameters.WheelScrollLines * 48
                : DiagramScrollViewer.ViewportWidth;
            DiagramScrollViewer.ScrollToHorizontalOffset(
                DiagramScrollViewer.HorizontalOffset - Math.Sign(e.Delta) * scrollDistance);
            e.Handled = true;
        }
    }

    private void Diagram_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_isHandMode || _connectionMode)
            return;

        _isPanningDiagram = true;
        _panLastPosition = e.GetPosition(DiagramScrollViewer);
        DiagramScrollViewer.CaptureMouse();
        e.Handled = true;
    }

    private void Diagram_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isPanningDiagram || e.LeftButton != MouseButtonState.Pressed)
            return;

        var currentPosition = e.GetPosition(DiagramScrollViewer);
        var delta = currentPosition - _panLastPosition;
        DiagramScrollViewer.ScrollToHorizontalOffset(DiagramScrollViewer.HorizontalOffset - delta.X);
        DiagramScrollViewer.ScrollToVerticalOffset(DiagramScrollViewer.VerticalOffset - delta.Y);
        _panLastPosition = currentPosition;
        e.Handled = true;
    }

    private void Diagram_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isPanningDiagram)
            return;

        _isPanningDiagram = false;
        DiagramScrollViewer.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void SetZoom(double zoom)
    {
        _zoom = Math.Clamp(Math.Round(zoom, 2), 0.25, 2.5);
        _zoomTransform.ScaleX = _zoom;
        _zoomTransform.ScaleY = _zoom;
        ZoomText.Text = $"{_zoom:P0}";
    }

    private void ZoomAt(double zoom, Point viewportPosition)
    {
        var canvasPosition = new Point(
            (DiagramScrollViewer.HorizontalOffset + viewportPosition.X) / _zoom,
            (DiagramScrollViewer.VerticalOffset + viewportPosition.Y) / _zoom);

        _isExpandingCanvas = true;
        try
        {
            SetZoom(zoom);
            DiagramScrollViewer.UpdateLayout();
            DiagramScrollViewer.ScrollToHorizontalOffset(
                canvasPosition.X * _zoom - viewportPosition.X);
            DiagramScrollViewer.ScrollToVerticalOffset(
                canvasPosition.Y * _zoom - viewportPosition.Y);
        }
        finally
        {
            _isExpandingCanvas = false;
        }
    }
}
