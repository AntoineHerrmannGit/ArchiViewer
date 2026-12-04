using ArchiViewer.Colors;
using ArchiViewer.Shapes;
using Models.Colors;
using Models.Shapes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ArchiViewer;

public partial class MainWindow
{
    private void BuildColorPalettes()
    {
        BuildColorPalette(FillColorPalette, ColorPaletteTarget.ShapeFill);
        BuildColorPalette(TextColorPalette, ColorPaletteTarget.ShapeText);
        BuildColorPalette(BorderColorPalette, ColorPaletteTarget.ShapeBorder);
        BuildColorPalette(EdgeColorPalette, ColorPaletteTarget.Edge);
        BuildColorPalette(GroupFillColorPalette, ColorPaletteTarget.GroupFill);
        BuildColorPalette(GroupTextColorPalette, ColorPaletteTarget.GroupText);
        BuildColorPalette(GroupBorderColorPalette, ColorPaletteTarget.GroupBorder);
    }

    private void BuildColorPalette(StackPanel palette, ColorPaletteTarget target)
    {
        palette.Children.Clear();
        var familyRow = new UniformGrid { Columns = 5 };
        if (IsTextColorTarget(target))
            AddDefaultTextSwatch(familyRow, target);
        else
            AddColorPaletteSwatch(familyRow, target, ColorEnum.Transparent, "Transparent");

        foreach (var family in ColorPaletteFamilies)
            AddColorFamilySwatch(familyRow, target, family);

        var shadeRow = new UniformGrid
        {
            Columns = 5,
            Margin = new Thickness(0, 5, 0, 0),
            Visibility = Visibility.Collapsed
        };
        _colorPaletteShadeRows[target] = shadeRow;
        palette.Children.Add(familyRow);
        palette.Children.Add(shadeRow);
    }

    private void AddColorPaletteSwatch(
        UniformGrid row, ColorPaletteTarget target, ColorEnum color, string accessibleName)
    {
        var button = new Button
        {
            Style = (Style)FindResource("PaletteSwatchButton"),
            Background = Brush(color),
            Tag = new ColorPaletteSwatch(target, color),
            BorderBrush = GetThemeBrush("ThemeControlBorderBrush"),
            Content = color == ColorEnum.Transparent ? "∅" : null
        };
        button.SetResourceReference(Control.ForegroundProperty, "ThemeSecondaryTextBrush");
        System.Windows.Automation.AutomationProperties.SetName(button, accessibleName);
        button.Click += ColorPaletteSwatch_Click;
        row.Children.Add(button);
    }

    private void AddColorFamilySwatch(
        UniformGrid row, ColorPaletteTarget target, ColorPaletteFamily family)
    {
        var button = new Button
        {
            Style = (Style)FindResource("PaletteSwatchButton"),
            Background = Brush(family.Shades[2]),
            Tag = new ColorPaletteFamilySwatch(target, family),
            BorderBrush = GetThemeBrush("ThemeControlBorderBrush")
        };
        button.SetResourceReference(Control.ForegroundProperty, "ThemeSecondaryTextBrush");
        System.Windows.Automation.AutomationProperties.SetName(button, family.Name);
        button.Click += ColorPaletteFamilySwatch_Click;
        row.Children.Add(button);
    }

    private void AddDefaultTextSwatch(UniformGrid row, ColorPaletteTarget target)
    {
        var button = new Button
        {
            Style = (Style)FindResource("PaletteSwatchButton"),
            Tag = new DefaultTextSwatch(target),
            ToolTip = "Couleur du thème"
        };
        button.SetResourceReference(Control.BackgroundProperty, "ThemePrimaryTextBrush");
        System.Windows.Automation.AutomationProperties.SetName(button, "Couleur du thème");
        button.Click += DefaultTextSwatch_Click;
        row.Children.Add(button);
    }

    private void UpdateColorPaletteSelections(
        DiagramNode? selectedNode,
        IReadOnlyCollection<DiagramNode> selectedNodes,
        bool showGroup,
        bool showEdge)
    {
        SetColorPaletteSelection(
            FillColorPalette, ColorPaletteTarget.ShapeFill, showEdge || showGroup ? null : selectedNode?.FillColor);
        SetColorPaletteSelection(
            BorderColorPalette, ColorPaletteTarget.ShapeBorder, showEdge || showGroup ? null : selectedNode?.BorderColor);
        SetColorPaletteSelection(
            EdgeColorPalette, ColorPaletteTarget.Edge, showEdge ? _selectedEdge?.StrokeColor : null);
        SetColorPaletteSelection(
            GroupFillColorPalette,
            ColorPaletteTarget.GroupFill,
            showGroup ? GetCommonValue(selectedNodes, node => node.FillColor) : null);
        SetColorPaletteSelection(
            GroupBorderColorPalette,
            ColorPaletteTarget.GroupBorder,
            showGroup ? GetCommonValue(selectedNodes, node => node.BorderColor) : null);

        var (hasCommonGroupTextColor, commonGroupTextColor) = GetCommonTextColor(selectedNodes);
        var selectedTextColor = selectedNode is not null
            ? selectedNode.TextColor
            : showGroup && hasCommonGroupTextColor ? commonGroupTextColor : null;
        var defaultTextColorIsSelected =
            selectedNode is not null && selectedNode.TextColor is null ||
            showGroup && hasCommonGroupTextColor && commonGroupTextColor is null;
        SetColorPaletteSelection(
            TextColorPalette,
            ColorPaletteTarget.ShapeText,
            selectedTextColor,
            defaultTextColorIsSelected);
        SetColorPaletteSelection(
            GroupTextColorPalette,
            ColorPaletteTarget.GroupText,
            selectedTextColor,
            defaultTextColorIsSelected);
    }

    private void SetColorPaletteSelection(
        StackPanel palette,
        ColorPaletteTarget target,
        ColorEnum? selectedColor,
        bool defaultTextColorIsSelected = false)
    {
        var paletteColor = selectedColor?.ToPaletteColor();
        var selectedFamily = paletteColor is { } color
            ? ColorPaletteFamilies.FirstOrDefault(family => family.Shades.Contains(color))
            : null;
        var familyRow = (UniformGrid)palette.Children[0];
        var shadeRow = _colorPaletteShadeRows[target];

        if (shadeRow.Tag is ColorPaletteFamily expandedFamily &&
            !ReferenceEquals(expandedFamily, selectedFamily))
        {
            shadeRow.Children.Clear();
            shadeRow.Tag = null;
            shadeRow.Visibility = Visibility.Collapsed;
        }

        foreach (var button in familyRow.Children.OfType<Button>())
        {
            var isSelected = button.Tag switch
            {
                DefaultTextSwatch swatch when swatch.Target == target =>
                    defaultTextColorIsSelected,
                ColorPaletteSwatch swatch when swatch.Target == target =>
                    paletteColor == swatch.Color,
                ColorPaletteFamilySwatch swatch when swatch.Target == target =>
                    ReferenceEquals(selectedFamily, swatch.Family),
                _ => false
            };
            button.IsEnabled = true;
            button.BorderThickness = isSelected ? new Thickness(3) : new Thickness(1);
            button.BorderBrush = GetThemeBrush(isSelected ? "Accent" : "ThemeControlBorderBrush");
        }

        foreach (var button in shadeRow.Children.OfType<Button>())
        {
            if (button.Tag is not ColorPaletteSwatch swatch || swatch.Target != target)
                continue;

            var isSelected = paletteColor == swatch.Color;
            button.IsEnabled = true;
            button.BorderThickness = isSelected ? new Thickness(3) : new Thickness(1);
            button.BorderBrush = GetThemeBrush(isSelected ? "Accent" : "ThemeControlBorderBrush");
        }
    }

    private static bool HasAdaptiveTextSurface(DiagramNode node) =>
        node.Shape != DiagramShapeKind.Text && node.ImageData is { Length: > 0 };

    private static bool IsTextColorTarget(ColorPaletteTarget target) =>
        target is ColorPaletteTarget.ShapeText or ColorPaletteTarget.GroupText;

    private static (bool IsCommon, ColorEnum? Color) GetCommonTextColor(
        IReadOnlyCollection<DiagramNode> nodes)
    {
        if (nodes.Count == 0)
            return (false, null);

        var color = nodes.First().TextColor;
        return nodes.All(node => node.TextColor == color)
            ? (true, color)
            : (false, null);
    }

    private void ColorPaletteSwatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ColorPaletteSwatch swatch })
            return;

        ApplyColorPaletteColor(swatch.Target, swatch.Color);
    }

    private void DefaultTextSwatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: DefaultTextSwatch swatch })
            return;

        ApplyColorPaletteColor(swatch.Target, null);
    }

    private void ColorPaletteFamilySwatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ColorPaletteFamilySwatch swatch })
            return;

        var color = GetInitialColorForFamily(swatch.Family);
        ShowColorPaletteShades(swatch.Target, swatch.Family);
        ApplyColorPaletteColor(swatch.Target, color);
    }

    private static ColorEnum GetInitialColorForFamily(ColorPaletteFamily family) => family.Shades[2];

    private void ShowColorPaletteShades(ColorPaletteTarget target, ColorPaletteFamily family)
    {
        var shadeRow = _colorPaletteShadeRows[target];
        if (!ReferenceEquals(shadeRow.Tag, family))
        {
            shadeRow.Children.Clear();
            for (var index = 0; index < family.Shades.Length; index++)
            {
                var name = $"{family.Name} {100 + index * 100}";
                AddColorPaletteSwatch(shadeRow, target, family.Shades[index], name);
            }
            shadeRow.Tag = family;
        }
        shadeRow.Visibility = Visibility.Visible;
    }

    private void ApplyColorPaletteColor(ColorPaletteTarget target, ColorEnum? color)
    {
        if (IsTextColorTarget(target))
        {
            ApplyTextColor(target, color);
            return;
        }

        if (color is not { } selectedColor)
            return;

        ApplyNonTextColor(target, selectedColor);
    }

    private void ApplyTextColor(ColorPaletteTarget target, ColorEnum? color)
    {
        var nodes = GetTextColorTargets(target);
        if (nodes.Count == 0)
            return;

        var changed = nodes.Any(node => node.TextColor != color);
        if (!changed)
        {
            UpdateSelection();
            return;
        }

        foreach (var node in nodes)
            node.TextColor = color;

        MarkDirty();
        UpdateNodeControls(nodes);
        UpdateSelection();
    }

    private List<DiagramNode> GetTextColorTargets(ColorPaletteTarget target)
    {
        if (target == ColorPaletteTarget.ShapeText)
            return _selectedNode is not null && _selectedNodeIds.Count == 1
                ? [_selectedNode]
                : [];

        var nodes = GetSelectedNodes();
        return nodes.Count >= 2 &&
               nodes[0].GroupId is Guid groupId &&
               nodes.All(node => node.GroupId == groupId)
            ? nodes
            : [];
    }

    private void ApplyNonTextColor(ColorPaletteTarget target, ColorEnum color)
    {
        var changed = false;
        List<DiagramNode>? nodesToRefresh = null;
        DiagramEdge? edgeToRefresh = null;

        switch (target)
        {
            case ColorPaletteTarget.ShapeFill when _selectedNode is not null && _selectedNodeIds.Count == 1:
                changed = _selectedNode.FillColor != color;
                _selectedNode.FillColor = color;
                nodesToRefresh = [_selectedNode];
                break;
            case ColorPaletteTarget.ShapeBorder when _selectedNode is not null && _selectedNodeIds.Count == 1:
                changed = _selectedNode.BorderColor != color;
                _selectedNode.BorderColor = color;
                nodesToRefresh = [_selectedNode];
                break;
            case ColorPaletteTarget.Edge when _selectedEdge is { } edge:
                changed = edge.StrokeColor != color;
                edge.StrokeColor = color;
                edgeToRefresh = edge;
                break;
            case ColorPaletteTarget.GroupFill:
            case ColorPaletteTarget.GroupBorder:
                var nodes = GetSelectedNodes();
                if (nodes.Count < 2 ||
                    nodes[0].GroupId is not Guid groupId ||
                    nodes.Any(node => node.GroupId != groupId))
                    return;

                foreach (var node in nodes)
                {
                    if (target == ColorPaletteTarget.GroupFill)
                    {
                        changed |= node.FillColor != color;
                        node.FillColor = color;
                    }
                    else
                    {
                        changed |= node.BorderColor != color;
                        node.BorderColor = color;
                    }
                }
                nodesToRefresh = nodes;
                break;
        }

        if (changed)
            MarkDirty();
        if (nodesToRefresh is not null && changed)
            UpdateNodeControls(nodesToRefresh);
        if (edgeToRefresh is not null)
        {
            if (changed)
                UpdateEdgeControl(edgeToRefresh);
            UpdateEdgeSelection();
        }
        UpdateSelection();
    }
}
