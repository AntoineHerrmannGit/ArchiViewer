using ArchiViewer.Colors;
using ArchiViewer.Fillings;
using ArchiViewer.Shapes;
using Models.Colors;
using Models.Shapes;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using PathShape = System.Windows.Shapes.Path;

namespace ArchiViewer;

public partial class MainWindow
{
    private FrameworkElement CreateNodeControl(DiagramNode node)
    {
        if (node.Shape == DiagramShapeKind.Text)
            UpdateTextNodeHeight(node);

        var element = CreateNodeElement(node);
        element.Width = node.Width;
        element.Height = node.Height;
        element.Tag = node;
        element.Cursor = _isHandMode ? Cursors.Hand : Cursors.SizeAll;
        element.ContextMenuOpening += Node_ContextMenuOpening;
        element.MouseLeftButtonDown += Node_MouseLeftButtonDown;
        element.MouseMove += Node_MouseMove;
        element.MouseLeftButtonUp += Node_MouseLeftButtonUp;
        Canvas.SetLeft(element, node.X);
        Canvas.SetTop(element, node.Y);
        Panel.SetZIndex(element, GetNodeLayerZIndex(node));
        return element;
    }

    private void UpdateNodeControls(IEnumerable<DiagramNode> nodes)
    {
        foreach (var node in nodes)
        {
            if (!_nodeElements.TryGetValue(node.Id, out var oldElement))
                continue;

            var index = DiagramCanvas.Children.IndexOf(oldElement);
            if (index < 0) continue;
            var newElement = CreateNodeControl(node);
            DiagramCanvas.Children.RemoveAt(index);
            DiagramCanvas.Children.Insert(index, newElement);
            _nodeElements[node.Id] = newElement;
        }
    }

    private void RefreshSelectionVisuals(IEnumerable<Guid>? nodeIds = null)
    {
        foreach (var nodeId in nodeIds ?? _nodeElements.Keys)
        {
            if (!_nodeElements.TryGetValue(nodeId, out var element) ||
                !_nodesById.TryGetValue(nodeId, out var node) ||
                element is not Grid grid)
                continue;

            var selected = IsSelected(node);
            var outline = grid.Children[grid.Children.Count - 2];
            var isTextNode = node.Shape == DiagramShapeKind.Text;
            var color = isTextNode
                ? Brushes.Transparent
                : GetLineStyleBrush(node.BorderColor, node.BorderStyle);
            var thickness = isTextNode ? node.BorderThickness
                : selected ? Math.Max(3, node.BorderThickness + 1)
                : node.BorderThickness;
            if (outline is System.Windows.Shapes.Shape shape)
            {
                shape.Stroke = color;
                shape.StrokeThickness = thickness;
                shape.StrokeDashArray = GetLineDashArray(node.BorderStyle);
                shape.StrokeDashCap = PenLineCap.Round;
            }
            else if (outline is Border border)
            {
                border.BorderBrush = color;
                border.BorderThickness = new Thickness(thickness);
            }

            Panel.SetZIndex(element, GetNodeLayerZIndex(node));
        }
    }

    private FrameworkElement CreateNodeElement(DiagramNode node)
    {
        var isTextNode = node.Shape == DiagramShapeKind.Text;
        var fill = isTextNode ? Brushes.Transparent : GetFillBrush(node);
        var border = isTextNode
            ? Brushes.Transparent
            : GetLineStyleBrush(node.BorderColor, node.BorderStyle);
        var dashArray = GetLineDashArray(node.BorderStyle);
        var borderThickness = isTextNode ? node.BorderThickness
            : IsSelected(node) ? Math.Max(3, node.BorderThickness + 1)
            : node.BorderThickness;
        FrameworkElement shape = node.Shape switch
        {
            DiagramShapeKind.Ellipse => new Ellipse { Fill = fill },
            DiagramShapeKind.Diamond => new PathShape
            {
                Data = CreateDiamondGeometry(node.Width, node.Height),
                Fill = fill,
                Stretch = Stretch.Fill
            },
            DiagramShapeKind.Text => new Border { Background = Brushes.Transparent },
            _ => new Border
            {
                Background = fill,
                CornerRadius = new CornerRadius(14)
            }
        };
        shape.Width = node.Width;
        shape.Height = node.Height;
        var image = isTextNode ? null : CreateImage(node);
        if (image is not null)
        {
            image.Clip = node.Shape switch
            {
                DiagramShapeKind.Ellipse => new EllipseGeometry(new Rect(0, 0, node.Width, node.Height)),
                DiagramShapeKind.Diamond => CreateDiamondGeometry(node.Width, node.Height),
                _ => new RectangleGeometry(new Rect(0, 0, node.Width, node.Height), 14, 14)
            };
        }
        var text = new TextBlock
        {
            Text = node.Title,
            Foreground = GetNodeLabelBrush(node),
            FontFamily = _diagramFontFamily,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            TextAlignment = isTextNode ? GetTextAlignment(node) : System.Windows.TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = isTextNode ? VerticalAlignment.Top : VerticalAlignment.Center,
            HorizontalAlignment = isTextNode ? HorizontalAlignment.Left : HorizontalAlignment.Center,
            Width = isTextNode ? Math.Max(1, node.Width - 8) : double.NaN,
            MaxWidth = Math.Max(1, node.Width - (isTextNode ? 8 : 48)),
            IsHitTestVisible = false
        };
        var titleSurface = new Border
        {
            Background = isTextNode ? Brushes.Transparent : GetNodeLabelSurfaceBrush(node),
            CornerRadius = isTextNode ? new CornerRadius(0) : new CornerRadius(6),
            Padding = isTextNode ? new Thickness(0) : new Thickness(6, 3, 6, 3),
            Width = isTextNode ? Math.Max(1, node.Width - 8) : double.NaN,
            HorizontalAlignment = isTextNode ? HorizontalAlignment.Left : HorizontalAlignment.Center,
            VerticalAlignment = isTextNode ? VerticalAlignment.Top : VerticalAlignment.Center,
            Margin = isTextNode ? new Thickness(4) : new Thickness(12),
            IsHitTestVisible = false,
            Child = text
        };

        var content = new Grid
        {
            Width = node.Width,
            Height = node.Height
        };
        content.Children.Add(shape);
        if (image is not null) content.Children.Add(image);
        FrameworkElement borderShape = node.Shape switch
        {
            DiagramShapeKind.Ellipse => new Ellipse
            {
                Stroke = border,
                StrokeThickness = borderThickness,
                StrokeDashArray = dashArray,
                StrokeDashCap = PenLineCap.Round,
                Fill = Brushes.Transparent
            },
            DiagramShapeKind.Diamond => new PathShape
            {
                Data = CreateDiamondGeometry(node.Width, node.Height),
                Stroke = border,
                StrokeThickness = borderThickness,
                StrokeDashArray = dashArray,
                StrokeDashCap = PenLineCap.Round,
                Fill = Brushes.Transparent,
                Stretch = Stretch.Fill,
                IsHitTestVisible = false
            },
            DiagramShapeKind.Text => new System.Windows.Shapes.Rectangle
            {
                Stroke = border,
                StrokeThickness = borderThickness,
                StrokeDashArray = dashArray,
                StrokeDashCap = PenLineCap.Round,
                Fill = Brushes.Transparent,
                IsHitTestVisible = false
            },
            _ => new System.Windows.Shapes.Rectangle
            {
                Stroke = border,
                StrokeThickness = borderThickness,
                StrokeDashArray = dashArray,
                StrokeDashCap = PenLineCap.Round,
                RadiusX = 14,
                RadiusY = 14,
                Fill = Brushes.Transparent,
                IsHitTestVisible = false
            }
        };
        content.Children.Add(borderShape);
        content.Children.Add(titleSurface);
        return content;
    }

    private static void UpdateTextNodeHeight(DiagramNode node)
    {
        var text = new TextBlock
        {
            Text = node.Title,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            Width = Math.Max(1, node.Width - 8)
        };
        text.Measure(new Size(text.Width, double.PositiveInfinity));
        node.Height = Math.Ceiling(Math.Max(16, text.DesiredSize.Height) + 8);
    }

    private static System.Windows.TextAlignment GetTextAlignment(DiagramNode node) =>
        node.TextAlignment switch
        {
            DiagramTextAlignment.Center => System.Windows.TextAlignment.Center,
            DiagramTextAlignment.Right => System.Windows.TextAlignment.Right,
            _ => System.Windows.TextAlignment.Left
        };

    private void BeginTitleEdit(DiagramNode node)
    {
        if (_editingTitleInput is not null ||
            !_nodeElements.TryGetValue(node.Id, out var element) ||
            element is not Grid grid ||
            grid.Children[^1] is not Border titleSurface)
            return;

        var isTextNode = node.Shape == DiagramShapeKind.Text;
        var editor = new TextBox
        {
            Text = node.Title,
            Foreground = GetNodeLabelBrush(node),
            FontFamily = _diagramFontFamily,
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            TextAlignment = isTextNode ? GetTextAlignment(node) : System.Windows.TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            VerticalContentAlignment = isTextNode ? VerticalAlignment.Top : VerticalAlignment.Center,
            Width = isTextNode ? Math.Max(1, node.Width - 8) : double.NaN,
            MaxWidth = Math.Max(1, node.Width - (isTextNode ? 8 : 48)),
            IsUndoEnabled = true
        };

        _editingTitleInput = editor;
        _editingTitleNode = node;
        _editingTitleOriginalText = node.Title;
        editor.TextChanged += InlineTitleInput_TextChanged;
        editor.KeyDown += InlineTitleInput_KeyDown;
        editor.LostKeyboardFocus += InlineTitleInput_LostKeyboardFocus;
        titleSurface.IsHitTestVisible = true;
        titleSurface.Child = editor;
        editor.Focus();
        editor.SelectAll();
    }

    private void InlineTitleInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox editor || !ReferenceEquals(editor, _editingTitleInput) ||
            _editingTitleNode is not { } node)
            return;

        node.Title = editor.Text;
        if (node.Shape == DiagramShapeKind.Text)
            UpdateTextNodeHeight(node);

        if (_nodeElements.TryGetValue(node.Id, out var element))
            element.Height = node.Height;
    }

    private void InlineTitleInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            FinishTitleEdit(commit: true);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            FinishTitleEdit(commit: false);
            e.Handled = true;
        }
    }

    private void InlineTitleInput_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        FinishTitleEdit(commit: true);

    private void FinishTitleEdit(bool commit)
    {
        if (_editingTitleInput is not { } editor || _editingTitleNode is not { } node)
            return;

        var originalText = _editingTitleOriginalText;
        _editingTitleInput = null;
        _editingTitleNode = null;
        _editingTitleOriginalText = string.Empty;
        node.Title = commit ? editor.Text : originalText;
        if (node.Shape == DiagramShapeKind.Text)
            UpdateTextNodeHeight(node);

        if (node.Title != originalText)
            MarkDirty();
        UpdateNodeControls([node]);
        if (_selectedNode?.Id == node.Id)
            UpdateSelection();
    }

    private static Geometry CreateDiamondGeometry(double width, double height)
    {
        var vertices = new[]
        {
            new Point(width / 2, 0),
            new Point(width, height / 2),
            new Point(width / 2, height),
            new Point(0, height / 2)
        };
        var edgeLength = (vertices[1] - vertices[0]).Length;
        var cornerRadius = Math.Min(12, edgeLength * 0.22);
        var corners = new (Point Before, Point After)[vertices.Length];

        for (var index = 0; index < vertices.Length; index++)
        {
            var vertex = vertices[index];
            var toPrevious = vertices[(index + vertices.Length - 1) % vertices.Length] - vertex;
            var toNext = vertices[(index + 1) % vertices.Length] - vertex;
            toPrevious.Normalize();
            toNext.Normalize();
            corners[index] = (vertex + toPrevious * cornerRadius, vertex + toNext * cornerRadius);
        }

        var figure = new PathFigure { StartPoint = corners[0].After, IsClosed = true };
        for (var index = 1; index < vertices.Length; index++)
        {
            figure.Segments.Add(new LineSegment(corners[index].Before, true));
            figure.Segments.Add(new QuadraticBezierSegment(
                vertices[index], corners[index].After, true));
        }
        figure.Segments.Add(new LineSegment(corners[0].Before, true));
        figure.Segments.Add(new QuadraticBezierSegment(
            vertices[0], corners[0].After, true));

        var geometry = new PathGeometry([figure]);
        geometry.Freeze();
        return geometry;
    }

    private Brush GetNodeLabelSurfaceBrush(DiagramNode node)
    {
        if (!HasAdaptiveTextSurface(node))
            return Brushes.Transparent;

        var textHex = node.TextColor?.ToHex() ?? (_isDarkMode ? "#E8EDF5" : "#303B35");
        return Brush(ColorsExtensions.GetBestContrastingHex(textHex));
    }

    private Image? CreateImage(DiagramNode node)
    {
        if (node.ImageData is null || node.ImageData.Length == 0) return null;
        return new Image
        {
            Source = GetDecodedImage(node),
            Stretch = Stretch.UniformToFill,
            Clip = new RectangleGeometry(new Rect(0, 0, node.Width, node.Height), 12, 12),
            IsHitTestVisible = false
        };
    }

    private BitmapImage GetDecodedImage(DiagramNode node)
    {
        if (node.ImageData is null || node.ImageData.Length == 0)
            throw new InvalidOperationException("La forme ne contient aucune image.");

        if (_decodedImageCache.TryGetValue(node.Id, out var cached) &&
            ReferenceEquals(cached.Data, node.ImageData))
            return cached.Bitmap;

        var bitmap = DecodeImage(node.ImageData);
        _decodedImageCache[node.Id] = (node.ImageData, bitmap);
        return bitmap;
    }

    private static BitmapImage DecodeImage(byte[] data)
    {
        using var stream = new MemoryStream(data);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void SelectNode(DiagramNode? node)
    {
        var previousSelection = _selectedNodeIds.ToArray();
        _selectedNodeIds.Clear();
        _selectedNode = node;
        if (node is not null)
        {
            foreach (var member in GetGroupMembers(node))
                _selectedNodeIds.Add(member.Id);
        }
        UpdateSelection();
        RefreshSelectionVisuals(previousSelection.Concat(_selectedNodeIds).Distinct());
    }

    private void UpdateSelection()
    {
        _updatingProperties = true;
        var selectedNodes = GetSelectedNodes();
        var isGroup = selectedNodes.Count > 1 &&
                      selectedNodes[0].GroupId is Guid selectedGroupId &&
                      selectedNodes.All(node => node.GroupId == selectedGroupId);
        var selected = selectedNodes.Count == 1 && !isGroup ? selectedNodes[0] : null;
        var showEdge = _selectedEdge is not null;
        var showGroup = isGroup && !showEdge;
        var showShape = selected is not null && !showEdge;
        var isTextNode = selected?.Shape == DiagramShapeKind.Text;

        ShapePropertiesPanel.Visibility = showShape ? Visibility.Visible : Visibility.Collapsed;
        TextLayoutProperties.Visibility = showShape && isTextNode
            ? Visibility.Visible
            : Visibility.Collapsed;
        ShapeFillProperties.Visibility = showShape && !isTextNode ? Visibility.Visible : Visibility.Collapsed;
        ShapeBorderProperties.Visibility = showShape && !isTextNode ? Visibility.Visible : Visibility.Collapsed;
        ShapeImageProperties.Visibility = showShape && !isTextNode ? Visibility.Visible : Visibility.Collapsed;
        EdgePropertiesPanel.Visibility = showEdge ? Visibility.Visible : Visibility.Collapsed;
        GroupPropertiesPanel.Visibility = showGroup ? Visibility.Visible : Visibility.Collapsed;
        EmptyProperties.Visibility = showShape || showEdge || showGroup || selectedNodes.Count > 0
            ? Visibility.Collapsed
            : Visibility.Visible;
        EmptyProperties.Text = selectedNodes.Count > 1
            ? $"{selectedNodes.Count} formes sélectionnées. Groupez-les pour éditer leurs propriétés ensemble."
            : "Sélectionnez une forme, un lien ou un groupe pour afficher ses propriétés.";
        PropertiesModeTitle.Text = showEdge ? "PROPRIÉTÉS DU LIEN"
            : showGroup ? "PROPRIÉTÉS DU GROUPE"
            : showShape ? isTextNode ? "PROPRIÉTÉS DU TEXTE" : "PROPRIÉTÉS DE LA FORME"
            : "PROPRIÉTÉS";
        GroupButton.IsEnabled = selectedNodes.Count > 1;
        UngroupButton.IsEnabled = selectedNodes.Any(node => node.GroupId is not null);
        PropertyUngroupButton.IsEnabled = showGroup;
        UpdateLayerProperties(showEdge || selectedNodes.Count > 0, selectedNodes, _selectedEdge);

        if (selected is not null)
        {
            TitleInput.Text = selected.Title;
            ShapeInput.SelectedIndex = (int)selected.Shape;
            TextAlignmentInput.SelectedIndex = (int)selected.TextAlignment;
            FillInput.SelectedItem = selected.Filling;
            BorderStyleInput.SelectedIndex = (int)selected.BorderStyle;
            ThicknessInput.Value = selected.BorderThickness;
            ImageHint.Text = selected.ImageData is { Length: > 0 } ? "Image intégrée au fichier" : "Aucune image";
        }
        if (showEdge && _selectedEdge is { } edge)
        {
            var targets = GetEdgeTargets(edge);
            var hasMultipleTargets = edge.HasMultipleTargets;
            EdgeLabelInput.Text = edge.Label;
            EdgeStrokeStyleInput.SelectedIndex = (int)edge.StrokeStyle;
            EdgeSourceInput.ItemsSource = _document.Nodes;
            EdgeTargetInput.ItemsSource = _document.Nodes;
            EdgeSourceInput.SelectedValue = edge.SourceId;
            EdgeTargetInput.SelectedValue = edge.TargetId;
            EdgeTargetTitle.Text = hasMultipleTargets ? $"Cibles ({targets.Count})" : "Cible";
            EdgeTargetInput.Visibility = hasMultipleTargets ? Visibility.Collapsed : Visibility.Visible;
            EdgeTargetsSummary.Text = string.Join(", ", targets.Select(target => target.Title));
            EdgeTargetsSummary.Visibility = hasMultipleTargets ? Visibility.Visible : Visibility.Collapsed;
            EdgeMergeHint.Visibility = hasMultipleTargets ? Visibility.Visible : Visibility.Collapsed;
            EdgeDirectionInput.SelectedIndex = (int)edge.Direction;
            EdgeRoutingInput.SelectedIndex = (int)edge.Routing;
            EdgeSplineHint.Visibility = !hasMultipleTargets && edge.Routing == EdgeRouting.Spline
                ? Visibility.Visible
                : Visibility.Collapsed;
            ResetSplineButton.Visibility = !hasMultipleTargets && edge.Routing == EdgeRouting.Spline
                ? Visibility.Visible
                : Visibility.Collapsed;
            ResetSplineButton.IsEnabled = !hasMultipleTargets && edge.Routing == EdgeRouting.Spline;
            EdgeManhattanHint.Visibility = !hasMultipleTargets && edge.Routing == EdgeRouting.Manhattan
                ? Visibility.Visible
                : Visibility.Collapsed;
            ResetManhattanPointButton.Visibility = !hasMultipleTargets && edge.Routing == EdgeRouting.Manhattan
                ? Visibility.Visible
                : Visibility.Collapsed;
            ResetManhattanPointButton.IsEnabled = !hasMultipleTargets && edge.Routing == EdgeRouting.Manhattan;
            EdgeManhattanBendInput.Visibility = !hasMultipleTargets && edge.Routing == EdgeRouting.Manhattan
                ? Visibility.Visible
                : Visibility.Collapsed;
            EdgeManhattanBendInput.SelectedIndex = edge.ManhattanBendCount - 1;
        }
        if (showGroup)
        {
            GroupSummary.Text = $"{selectedNodes.Count} formes groupées — déplacées et modifiées ensemble.";
            GroupFillInput.SelectedItem = GetCommonValue(selectedNodes, node => node.Filling);
            var commonBorderStyle = GetCommonValue(selectedNodes, node => node.BorderStyle);
            GroupBorderStyleInput.SelectedIndex = commonBorderStyle is { } borderStyle
                ? (int)borderStyle
                : -1;
        }
        UpdateColorPaletteSelections(selected, selectedNodes, showGroup, showEdge);
        if (selected is null)
        {
            TitleInput.Text = string.Empty;
            ImageHint.Text = selectedNodes.Count > 1 ? "Sélection multiple" : "Aucune forme sélectionnée";
        }
        _updatingProperties = false;
    }

    private static T? GetCommonValue<T>(IReadOnlyCollection<DiagramNode> nodes, Func<DiagramNode, T> getValue)
        where T : struct
    {
        if (nodes.Count == 0) return null;
        var value = getValue(nodes.First());
        return nodes.All(node => EqualityComparer<T>.Default.Equals(getValue(node), value)) ? value : null;
    }

    private List<DiagramNode> GetSelectedNodes() =>
        _document.Nodes.Where(node => _selectedNodeIds.Contains(node.Id)).ToList();

    private IEnumerable<DiagramNode> GetGroupMembers(DiagramNode node) =>
        node.GroupId is Guid groupId
            ? _document.Nodes.Where(member => member.GroupId == groupId)
            : [_document.Nodes.First(member => member.Id == node.Id)];

    private bool IsSelected(DiagramNode node) => _selectedNodeIds.Contains(node.Id);

    private void ToggleNodeSelection(DiagramNode node)
    {
        var previousSelection = _selectedNodeIds.ToArray();
        var members = GetGroupMembers(node).ToList();
        if (members.All(IsSelected))
        {
            foreach (var member in members)
                _selectedNodeIds.Remove(member.Id);
            if (_selectedNode is not null && !_selectedNodeIds.Contains(_selectedNode.Id))
                _selectedNode = GetSelectedNodes().LastOrDefault();
        }
        else
        {
            foreach (var member in members)
                _selectedNodeIds.Add(member.Id);
            _selectedNode = node;
        }

        UpdateSelection();
        RefreshSelectionVisuals(previousSelection.Concat(_selectedNodeIds).Distinct());
    }

    private void Node_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not FrameworkElement element || element.Tag is not DiagramNode node) return;

        if (!IsSelected(node))
        {
            var previousSelection = _selectedNodeIds.ToArray();
            _selectedNodeIds.Clear();
            _selectedNode = node;
            foreach (var member in GetGroupMembers(node))
                _selectedNodeIds.Add(member.Id);
            UpdateSelection();
            RefreshSelectionVisuals(previousSelection.Concat(_selectedNodeIds).Distinct());
        }

        var contextMenu = CreateNodeContextMenu(node);
        contextMenu.PlacementTarget = element;
        contextMenu.Placement = PlacementMode.MousePoint;
        e.Handled = true;
        contextMenu.IsOpen = true;
    }

    private ContextMenu CreateNodeContextMenu(DiagramNode node)
    {
        var menu = new ContextMenu();
        var selectedNodes = GetSelectedNodes();
        var editProperties = new MenuItem
        {
            Header = "Modifier les propriétés…",
            IsEnabled = selectedNodes.Count == 1
        };
        editProperties.Click += (_, _) =>
        {
            TitleInput.Focus();
            TitleInput.SelectAll();
        };
        menu.Items.Add(editProperties);
        menu.Items.Add(CreateChoiceMenu(
            "Forme",
            node,
            selectedNodes,
            Enum.GetValues<DiagramShapeKind>(),
            item => item.Shape,
            (item, value) => item.Shape = value));
        if (selectedNodes.Any(item => item.Shape != DiagramShapeKind.Text))
        {
            menu.Items.Add(CreateChoiceMenu(
                "Remplissage",
                node,
                selectedNodes,
                Enum.GetValues<FillingStyle>(),
                item => item.Filling,
                (item, value) => item.Filling = value));
            menu.Items.Add(CreateColorPaletteMenu(
                "Couleur de remplissage",
                node,
                selectedNodes,
                item => item.FillColor,
                (item, value) => item.FillColor = value,
                includeTransparent: true));
            menu.Items.Add(CreateColorPaletteMenu(
                "Couleur du contour",
                node,
                selectedNodes,
                item => item.BorderColor,
                (item, value) => item.BorderColor = value,
                includeTransparent: true));
            menu.Items.Add(CreateChoiceMenu(
                "Style du contour",
                node,
                selectedNodes,
                Enum.GetValues<LineStyle>(),
                item => item.BorderStyle,
                (item, value) => item.BorderStyle = value));
            menu.Items.Add(CreateChoiceMenu(
                "Épaisseur du contour",
                node,
                selectedNodes,
                new[] { 1, 2, 3, 4, 6, 8 },
                item => item.BorderThickness,
                (item, value) => item.BorderThickness = value));
        }
        menu.Items.Add(new Separator());

        var groupIds = selectedNodes
            .Where(item => item.GroupId is not null)
            .Select(item => item.GroupId!.Value)
            .ToHashSet();
        var groupMenuItem = new MenuItem
        {
            Header = "Grouper la sélection",
            IsEnabled = selectedNodes.Count > 1
        };
        groupMenuItem.Click += (_, _) => Group_Click(this, new RoutedEventArgs());
        menu.Items.Add(groupMenuItem);
        var ungroupMenuItem = new MenuItem
        {
            Header = "Dégrouper",
            IsEnabled = groupIds.Count > 0
        };
        ungroupMenuItem.Click += (_, _) => Ungroup_Click(this, new RoutedEventArgs());
        menu.Items.Add(ungroupMenuItem);
        menu.Items.Add(new Separator());
        var bringToFront = new MenuItem { Header = "Passer au premier plan" };
        bringToFront.Click += (_, _) => MoveSelectedElementsToFront();
        menu.Items.Add(bringToFront);
        var sendToBack = new MenuItem { Header = "Passer à l’arrière-plan" };
        sendToBack.Click += (_, _) => MoveSelectedElementsToBack();
        menu.Items.Add(sendToBack);
        menu.Items.Add(new Separator());
        if (selectedNodes.Count == 1 && node.Shape != DiagramShapeKind.Text)
        {
            var chooseImageMenuItem = new MenuItem { Header = "Choisir une image…" };
            chooseImageMenuItem.Click += (_, _) => ChooseImage_Click(this, new RoutedEventArgs());
            menu.Items.Add(chooseImageMenuItem);
        }
        var deleteMenuItem = new MenuItem
        {
            Header = "Supprimer"
        };
        deleteMenuItem.Click += (_, _) => Delete_Click(this, new RoutedEventArgs());
        menu.Items.Add(deleteMenuItem);
        return menu;
    }

    private MenuItem CreateChoiceMenu<T>(
        string header,
        DiagramNode node,
        IReadOnlyList<DiagramNode> targets,
        IEnumerable<T> options,
        Func<DiagramNode, T> getValue,
        Action<DiagramNode, T> setValue) where T : notnull
    {
        var parent = new MenuItem { Header = header };
        foreach (var option in options)
        {
            var item = new MenuItem
            {
                Header = option.ToString(),
                IsCheckable = true,
                IsChecked = targets.Count > 0 && targets.All(target => EqualityComparer<T>.Default.Equals(getValue(target), option))
            };
            item.Click += (_, _) => ApplyContextChange(node, target => setValue(target, option), $"{header} : {option}");
            parent.Items.Add(item);
        }
        return parent;
    }

    private MenuItem CreateColorPaletteMenu(
        string header,
        DiagramNode node,
        IReadOnlyList<DiagramNode> targets,
        Func<DiagramNode, ColorEnum> getColor,
        Action<DiagramNode, ColorEnum> setColor,
        bool includeTransparent)
    {
        var parent = new MenuItem { Header = header };
        if (includeTransparent)
        {
            var transparent = new MenuItem
            {
                Header = CreateColorMenuSwatch(ColorEnum.Transparent),
                IsCheckable = true,
                IsChecked = targets.Count > 0 && targets.All(target => getColor(target) == ColorEnum.Transparent)
            };
            System.Windows.Automation.AutomationProperties.SetName(transparent, "Transparent");
            transparent.Click += (_, _) => ApplyContextChange(
                node, target => setColor(target, ColorEnum.Transparent), "Couleur mise à jour");
            parent.Items.Add(transparent);
        }

        foreach (var family in ColorPaletteFamilies)
        {
            var familyMenu = new MenuItem { Header = CreateColorMenuSwatch(family.Shades[2]) };
            System.Windows.Automation.AutomationProperties.SetName(familyMenu, family.Name);
            for (var index = 0; index < family.Shades.Length; index++)
            {
                var color = family.Shades[index];
                var item = new MenuItem
                {
                    Header = CreateColorMenuSwatch(color),
                    IsCheckable = true,
                    IsChecked = targets.Count > 0 &&
                                targets.All(target => getColor(target).ToPaletteColor() == color)
                };
                System.Windows.Automation.AutomationProperties.SetName(item, $"{family.Name} {100 + index * 100}");
                item.Click += (_, _) => ApplyContextChange(
                    node, target => setColor(target, color), "Couleur mise à jour");
                familyMenu.Items.Add(item);
            }
            parent.Items.Add(familyMenu);
        }

        return parent;
    }

    private Border CreateColorMenuSwatch(ColorEnum color)
    {
        var swatch = new Border
        {
            Width = 25,
            Height = 18,
            Background = Brush(color),
            BorderBrush = GetThemeBrush("ThemeControlBorderBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3)
        };
        if (color == ColorEnum.Transparent)
        {
            var mark = new TextBlock
            {
                Text = "×",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            mark.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSecondaryTextBrush");
            swatch.Child = mark;
        }
        return swatch;
    }

    private void ApplyContextChange(DiagramNode node, Action<DiagramNode> change, string description)
    {
        var targets = GetSelectedNodes();
        if (targets.Count == 0) targets = GetGroupMembers(node).ToList();
        foreach (var target in targets)
            change(target);

        MarkDirty();
        UpdateSelection();
        UpdateNodeControls(targets);
        StatusText.Text = description;
    }

    private void Node_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element || element.Tag is not DiagramNode node) return;
        if (_editingTitleInput is not null)
        {
            if (_editingTitleNode?.Id == node.Id)
                return;
            FinishTitleEdit(commit: true);
        }
        if (_connectionMode)
        {
            if (_connectionSource is null)
            {
                _connectionSource = node;
                StatusText.Text = $"Source : {node.Title}. Cliquez sur une forme cible.";
            }
            else if (_connectionSource.Id != node.Id)
            {
                var edge = new DiagramEdge
                {
                    SourceId = _connectionSource.Id,
                    TargetId = node.Id,
                    Direction = GetSelectedEnum(NewEdgeDirectionInput, EdgeDirection.Forward),
                    Routing = GetSelectedEnum(NewEdgeRoutingInput, EdgeRouting.Straight),
                    LayerOrder = GetFrontLayerOrder()
                };
                _document.Edges.Add(edge);
                AddEdgeControl(edge);
                MarkDirty();
                _connectionSource = null;
                _connectionMode = false;
                ConnectButton.Background = GetThemeBrush("ThemeSidebarButtonResetBrush");
                UpdateInteractionModeVisuals();
                StatusText.Text = "Lien créé";
            }
            e.Handled = true;
            return;
        }

        if (e.ClickCount >= 2 && (Keyboard.Modifiers & ModifierKeys.Control) == 0)
        {
            if (!IsSelected(node))
                SelectNode(node);
            BeginTitleEdit(node);
            e.Handled = true;
            return;
        }

        if (_selectedEdge is not null)
        {
            _selectedEdge = null;
            UpdateEdgeSelection();
        }

        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            ToggleNodeSelection(node);
            e.Handled = true;
            return;
        }

        if (!IsSelected(node))
            SelectNode(node);
        _draggedElement = element;
        _dragStart = e.GetPosition(DiagramCanvas);
        _dragStartPositions = GetSelectedNodes().ToDictionary(
            selected => selected.Id,
            selected => new Point(selected.X, selected.Y));
        _dragMoved = false;
        element.CaptureMouse();
        e.Handled = true;
    }

    private void Node_MouseMove(object sender, MouseEventArgs e)
    {
        if (_draggedElement is null || e.LeftButton != MouseButtonState.Pressed) return;
        var current = e.GetPosition(DiagramCanvas);
        var deltaX = current.X - _dragStart.X;
        var deltaY = current.Y - _dragStart.Y;
        _dragMoved |= deltaX != 0 || deltaY != 0;
        foreach (var (nodeId, start) in _dragStartPositions)
        {
            if (!_nodesById.TryGetValue(nodeId, out var node)) continue;
            node.X = Math.Max(0, start.X + deltaX);
            node.Y = Math.Max(0, start.Y + deltaY);
            if (!_nodeElements.TryGetValue(node.Id, out var element)) continue;
            Canvas.SetLeft(element, node.X);
            Canvas.SetTop(element, node.Y);
        }
        UpdateEdges();
    }

    private void Node_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragMoved) MarkDirty();
        _draggedElement?.ReleaseMouseCapture();
        _draggedElement = null;
        _dragStartPositions.Clear();
        _dragMoved = false;
    }

    private void UpdateEdges()
    {
        _updatedEdgeIds.Clear();
        foreach (var nodeId in _dragStartPositions.Keys)
        {
            if (!_edgesByNodeId.TryGetValue(nodeId, out var adjacentEdges)) continue;
            foreach (var edge in adjacentEdges)
            {
                if (!_updatedEdgeIds.Add(edge.Id) ||
                    !_nodesById.ContainsKey(edge.SourceId) ||
                    !edge.GetTargetIds().All(_nodesById.ContainsKey))
                    continue;

                UpdateEdgeControl(edge);
            }
        }
    }
}
