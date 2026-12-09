using System.Windows.Input;
using ArchiViewer.Domain.Styling;

namespace ArchiViewer.Presentation.Menus;

/// <summary>Élément de menu contextuel décrit par des données ; la vue le transforme en MenuItem.</summary>
public sealed class MenuItemViewModel
{
    public string? Header { get; init; }

    /// <summary>Pastille de couleur affichée à la place du texte (menus de couleur).</summary>
    public ColorEnum? Swatch { get; init; }

    /// <summary>Nom lu par les lecteurs d’écran.</summary>
    public string? AccessibleName { get; init; }

    public ICommand? Command { get; init; }

    public bool IsCheckable { get; init; }
    public bool IsChecked { get; init; }
    public bool IsEnabled { get; init; } = true;
    public bool IsSeparator { get; init; }

    public IReadOnlyList<MenuItemViewModel> Children { get; init; } = [];

    public static MenuItemViewModel Separator { get; } = new() { IsSeparator = true };
}
