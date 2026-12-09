using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using ArchiViewer.Presentation.Menus;
using ArchiViewer.UI.Controls.Rendering;
using ArchiViewer.UI.Controls.Themes;

namespace ArchiViewer.UI.Views.Menus;

/// <summary>Construit un menu contextuel WPF à partir des éléments décrits par les ViewModels.</summary>
public static class ContextMenuFactory
{
    public static ContextMenu Create(IEnumerable<MenuItemViewModel> items)
    {
        var menu = new ContextMenu();
        foreach (var item in items)
            menu.Items.Add(CreateItem(item));
        return menu;
    }

    private static Control CreateItem(MenuItemViewModel item)
    {
        if (item.IsSeparator)
            return new Separator();

        var menuItem = new MenuItem
        {
            Header = item.Swatch is { } color ? CreateSwatch(color) : item.Header,
            IsCheckable = item.IsCheckable,
            IsChecked = item.IsChecked,
            IsEnabled = item.IsEnabled,
            Command = item.Command
        };
        if (item.AccessibleName is { } name)
            AutomationProperties.SetName(menuItem, name);
        foreach (var child in item.Children)
            menuItem.Items.Add(CreateItem(child));
        return menuItem;
    }

    /// <summary>Pastille de couleur des menus (25 × 18) ; la couleur transparente est marquée d’une croix.</summary>
    private static Border CreateSwatch(Domain.Styling.ColorEnum color)
    {
        var swatch = new Border
        {
            Width = 25,
            Height = 18,
            Background = DiagramBrushes.Solid(color),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3)
        };
        swatch.SetResourceReference(Border.BorderBrushProperty, ThemePalette.ControlBorderBrush);
        if (color == Domain.Styling.ColorEnum.Transparent)
        {
            var mark = new TextBlock { Text = "×", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            mark.SetResourceReference(TextBlock.ForegroundProperty, ThemePalette.SecondaryTextBrush);
            swatch.Child = mark;
        }
        return swatch;
    }
}
