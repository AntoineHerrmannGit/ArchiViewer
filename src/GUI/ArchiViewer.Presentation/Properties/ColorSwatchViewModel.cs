using System.Windows.Input;
using ArchiViewer.Domain.Styling;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Properties;

/// <summary>Pastille de la palette.</summary>
public sealed class ColorSwatchViewModel : ObservableObject
{
    private bool _isSelected;

    public ColorSwatchViewModel(ColorEnum? color, string accessibleName, ICommand command, ColorFamily? family = null)
    {
        Color = color;
        AccessibleName = accessibleName;
        Command = command;
        Family = family;
    }

    /// <summary>Couleur affichée ; null pour la couleur du thème (pastille de la couleur du texte).</summary>
    public ColorEnum? Color { get; }

    public bool IsThemeColor => Color is null;
    public bool IsTransparent => Color == ColorEnum.Transparent;

    /// <summary>Famille ouverte par la pastille (pastilles de la première rangée).</summary>
    public ColorFamily? Family { get; }

    public string AccessibleName { get; }

    public ICommand Command { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
