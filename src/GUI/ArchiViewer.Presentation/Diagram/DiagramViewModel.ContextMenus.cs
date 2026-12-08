using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Presentation.Menus;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>Menus contextuels des formes et des liens.</summary>
public sealed partial class DiagramViewModel
{
    /// <summary>Menu d’une forme ; la forme (et son groupe) est d’abord sélectionnée si elle ne l’était pas.</summary>
    public IReadOnlyList<MenuItemViewModel> OpenNodeContextMenu(Guid nodeId)
    {
        if (!Editor.Index.TryGetNode(nodeId, out var node))
            return [];

        FinishTitleEdit(commit: true);
        if (!Selection.NodeIds.Contains(nodeId))
            SelectNode(nodeId);

        var targets = GetSelectedNodes();
        var targetIds = targets.Select(target => target.Id).ToList();
        var items = new List<MenuItemViewModel>
        {
            new()
            {
                Header = "Modifier les propriétés…",
                IsEnabled = targets.Count == 1,
                Command = new RelayCommand(() => FocusTitleRequested?.Invoke(this, EventArgs.Empty))
            },
            ChoiceMenu("Forme", Labels.Shapes, targets, item => item.Shape,
                value => Editor.SetShape(targetIds, value))
        };

        if (targets.Any(target => !target.IsText))
        {
            items.Add(ChoiceMenu("Remplissage", Labels.Fillings, targets, item => item.Filling,
                value => Editor.SetFilling(targetIds, value)));
            items.Add(ColorMenu("Couleur de remplissage", targets, item => item.FillColor,
                color => Editor.SetFillColor(targetIds, color)));
            items.Add(ColorMenu("Couleur du contour", targets, item => item.BorderColor,
                color => Editor.SetBorderColor(targetIds, color)));
            items.Add(ChoiceMenu("Style du contour", Labels.LineStyles, targets, item => item.BorderStyle,
                value => Editor.SetBorderStyle(targetIds, value)));
            items.Add(ChoiceMenu("Épaisseur du contour",
                Labels.BorderThicknesses.Select(value => new Option<int>(value, value.ToString(System.Globalization.CultureInfo.CurrentCulture))).ToList(),
                targets, item => item.BorderThickness,
                value => Editor.SetBorderThickness(targetIds, value)));
        }

        items.Add(MenuItemViewModel.Separator);
        items.Add(new MenuItemViewModel
        {
            Header = "Grouper la sélection",
            IsEnabled = targets.Count > 1,
            Command = new RelayCommand(GroupSelection)
        });
        items.Add(new MenuItemViewModel
        {
            Header = "Dégrouper",
            IsEnabled = targets.Any(target => target.GroupId is not null),
            Command = new RelayCommand(UngroupSelection)
        });
        items.Add(MenuItemViewModel.Separator);
        items.Add(new MenuItemViewModel { Header = "Passer au premier plan", Command = MoveToFrontCommand });
        items.Add(new MenuItemViewModel { Header = "Passer à l’arrière-plan", Command = MoveToBackCommand });
        items.Add(MenuItemViewModel.Separator);
        if (targets.Count == 1 && !node.IsText)
            items.Add(new MenuItemViewModel { Header = "Choisir une image…", Command = new RelayCommand(() => ChooseImage()) });
        items.Add(new MenuItemViewModel { Header = "Supprimer", Command = DeleteSelectionCommand });
        return items;
    }

    /// <summary>Menu d’un lien ; le lien est d’abord sélectionné.</summary>
    public IReadOnlyList<MenuItemViewModel> OpenEdgeContextMenu(Guid edgeId)
    {
        if (!Editor.Index.TryGetEdge(edgeId, out var edge))
            return [];

        FinishTitleEdit(commit: true);
        SelectEdge(edgeId);
        var items = new List<MenuItemViewModel>
        {
            EdgeChoiceMenu("Sens", Labels.Directions, edge.Direction, value => Editor.SetEdgeDirection(edgeId, value)),
            EdgeChoiceMenu("Tracé", Labels.Routings, edge.Routing, value => Editor.SetEdgeRouting(edgeId, value)),
            EdgeChoiceMenu("Style du trait", Labels.LineStyles, edge.StrokeStyle, value => Editor.SetEdgeStrokeStyle(edgeId, value))
        };

        var mergeable = Editor.GetMergeableOutgoingEdges(edgeId);
        var mergedTargetCount = Editor.GetMergedTargetCount(edgeId);
        if (mergeable.Count > 1 && mergedTargetCount > 1)
        {
            items.Add(new MenuItemViewModel
            {
                Header = $"Fusionner les liens sortants ({mergedTargetCount} cibles)",
                Command = new RelayCommand(() => MergeOutgoingEdges(edgeId))
            });
        }

        items.Add(MenuItemViewModel.Separator);
        items.Add(new MenuItemViewModel { Header = "Passer au premier plan", Command = MoveToFrontCommand });
        items.Add(new MenuItemViewModel { Header = "Passer à l’arrière-plan", Command = MoveToBackCommand });
        items.Add(MenuItemViewModel.Separator);
        items.Add(new MenuItemViewModel { Header = "Supprimer le lien", Command = new RelayCommand(() => DeleteEdge(edgeId)) });
        return items;
    }

    public void MergeOutgoingEdges(Guid edgeId)
    {
        var targetCount = Editor.GetMergedTargetCount(edgeId);
        if (!Editor.MergeOutgoingEdges(edgeId))
            return;

        AfterEdit($"Liens fusionnés en une branche commune vers {targetCount} cibles");
        RaiseSelectionChanged();
    }

    private MenuItemViewModel ChoiceMenu<T>(
        string header,
        IReadOnlyList<Option<T>> options,
        IReadOnlyList<DiagramNode> targets,
        Func<DiagramNode, T> getValue,
        Action<T> apply) =>
        new()
        {
            Header = header,
            Children = options.Select(option => new MenuItemViewModel
            {
                Header = option.Label,
                IsCheckable = true,
                IsChecked = targets.Count > 0 && targets.All(target => EqualityComparer<T>.Default.Equals(getValue(target), option.Value)),
                Command = new RelayCommand(() => ApplyMenuChange(() => apply(option.Value), $"{header} : {option.Label}"))
            }).ToList()
        };

    private MenuItemViewModel EdgeChoiceMenu<T>(string header, IReadOnlyList<Option<T>> options, T current, Action<T> apply) =>
        new()
        {
            Header = header,
            Children = options.Select(option => new MenuItemViewModel
            {
                Header = option.Label,
                IsCheckable = true,
                IsChecked = EqualityComparer<T>.Default.Equals(current, option.Value),
                Command = new RelayCommand(() => ApplyMenuChange(() => apply(option.Value), $"{header} : {option.Label}"))
            }).ToList()
        };

    private MenuItemViewModel ColorMenu(
        string header,
        IReadOnlyList<DiagramNode> targets,
        Func<DiagramNode, ColorEnum> getColor,
        Action<ColorEnum> apply)
    {
        MenuItemViewModel ColorItem(ColorEnum color, string name, bool isChecked) => new()
        {
            Swatch = color,
            AccessibleName = name,
            IsCheckable = true,
            IsChecked = isChecked,
            Command = new RelayCommand(() => ApplyMenuChange(() => apply(color), "Couleur mise à jour"))
        };

        var children = new List<MenuItemViewModel>
        {
            ColorItem(ColorEnum.Transparent, "Transparent",
                targets.Count > 0 && targets.All(target => getColor(target) == ColorEnum.Transparent))
        };
        foreach (var family in ColorPalette.Families)
        {
            children.Add(new MenuItemViewModel
            {
                Swatch = family.DefaultShade,
                AccessibleName = family.Name,
                Children = family.Shades.Select((shade, index) => ColorItem(shade, family.GetShadeName(index),
                    targets.Count > 0 && targets.All(target => getColor(target).ToPaletteColor() == shade))).ToList()
            });
        }
        return new MenuItemViewModel { Header = header, Children = children };
    }

    private void ApplyMenuChange(Action change, string message)
    {
        change();
        AfterEdit(message);
        RaiseSelectionChanged();
    }
}
