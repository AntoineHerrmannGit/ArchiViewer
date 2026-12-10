using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ArchiViewer.Presentation.Menus;
using ArchiViewer.Presentation.Toolbox;
using ArchiViewer.UI.Views.Menus;

namespace ArchiViewer.UI.Views.Toolbox;

/// <summary>
/// Boîte à outils (liée à ToolboxViewModel) ; affiche sous le bouton « Optimiser » le choix du moteur et lance le
/// glisser-déposer d’un modèle de forme vers le diagramme.
/// </summary>
public partial class ToolboxView : UserControl
{
    private LayoutCommand? _layout;
    private Point? _dragStart;

    public ToolboxView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach((DataContext as ToolboxViewModel)?.Layout);
        Loaded += (_, _) => Attach((DataContext as ToolboxViewModel)?.Layout);
        Unloaded += (_, _) => Attach(null);
    }

    private void Attach(LayoutCommand? layout)
    {
        if (ReferenceEquals(layout, _layout))
            return;
        if (_layout is not null)
            _layout.EngineChoiceRequested -= ShowEngineChoices;
        _layout = layout;
        if (_layout is not null)
            _layout.EngineChoiceRequested += ShowEngineChoices;
    }

    private void ShowEngineChoices(object? sender, IReadOnlyList<MenuItemViewModel> choices)
    {
        var menu = ContextMenuFactory.Create(choices);
        menu.PlacementTarget = OptimizeButton;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private void LibraryItem_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) =>
        _dragStart = e.GetPosition(this);

    private void LibraryItem_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragStart is not { } start || e.LeftButton != MouseButtonState.Pressed)
        {
            _dragStart = null;
            return;
        }

        var offset = e.GetPosition(this) - start;
        if (Math.Abs(offset.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(offset.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        _dragStart = null;
        if (sender is FrameworkElement { DataContext: ShapeTemplateItemViewModel item } element)
        {
            DragDrop.DoDragDrop(element, new DataObject(typeof(ShapeTemplateItemViewModel), item), DragDropEffects.Copy);
            e.Handled = true;
        }
    }
}
