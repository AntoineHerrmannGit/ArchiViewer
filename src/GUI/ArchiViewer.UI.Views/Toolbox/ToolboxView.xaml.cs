using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ArchiViewer.Presentation.Menus;
using ArchiViewer.Presentation.Toolbox;
using ArchiViewer.UI.Views.Menus;

namespace ArchiViewer.UI.Views.Toolbox;

/// <summary>Boîte à outils (liée à ToolboxViewModel) ; affiche sous le bouton « Optimiser » le choix du moteur.</summary>
public partial class ToolboxView : UserControl
{
    private LayoutCommand? _layout;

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
}
