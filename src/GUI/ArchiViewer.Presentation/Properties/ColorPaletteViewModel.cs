using System.Collections.ObjectModel;
using System.Windows.Input;
using ArchiViewer.Domain.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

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

/// <summary>
/// Palette : une première rangée (transparent ou couleur du thème, puis une pastille par famille)
/// et une rangée de teintes qui s’ouvre quand on choisit une famille.
/// </summary>
public sealed class ColorPaletteViewModel : ObservableObject
{
    private readonly Action<ColorEnum?> _apply;
    private ColorFamily? _expandedFamily;
    private ColorEnum? _selectedColor;
    private bool _themeColorSelected;

    /// <param name="isTextPalette">Palette de la couleur du texte : la première pastille est la couleur du thème.</param>
    /// <param name="apply">Applique la couleur choisie (null : couleur du thème).</param>
    public ColorPaletteViewModel(bool isTextPalette, Action<ColorEnum?> apply)
    {
        _apply = apply;
        IsTextPalette = isTextPalette;
        var swatches = new List<ColorSwatchViewModel>
        {
            isTextPalette
                ? new ColorSwatchViewModel(null, "Couleur du thème", new RelayCommand(() => _apply(null)))
                : CreateColorSwatch(ColorEnum.Transparent, "Transparent")
        };
        swatches.AddRange(ColorPalette.Families.Select(family =>
            new ColorSwatchViewModel(family.DefaultShade, family.Name, new RelayCommand(() => SelectFamily(family)), family)));
        Swatches = swatches;
    }

    public bool IsTextPalette { get; }

    /// <summary>Première rangée.</summary>
    public IReadOnlyList<ColorSwatchViewModel> Swatches { get; }

    /// <summary>Teintes de la famille ouverte.</summary>
    public ObservableCollection<ColorSwatchViewModel> Shades { get; } = [];

    public bool AreShadesVisible => _expandedFamily is not null;

    public ColorFamily? ExpandedFamily => _expandedFamily;

    /// <summary>
    /// Met à jour la sélection affichée. La rangée de teintes se referme si la couleur n’appartient plus à la famille ouverte.
    /// </summary>
    public void SetSelection(ColorEnum? color, bool themeColorSelected = false)
    {
        _selectedColor = color?.ToPaletteColor();
        _themeColorSelected = themeColorSelected;
        var family = ColorPalette.FindFamily(_selectedColor);
        if (_expandedFamily is not null && !ReferenceEquals(_expandedFamily, family))
            Collapse();

        foreach (var swatch in Swatches)
        {
            swatch.IsSelected = swatch.Family is { } swatchFamily
                ? ReferenceEquals(swatchFamily, family)
                : swatch.IsThemeColor ? _themeColorSelected : _selectedColor == swatch.Color;
        }
        foreach (var shade in Shades)
            shade.IsSelected = _selectedColor == shade.Color;
    }

    private void SelectFamily(ColorFamily family)
    {
        if (!ReferenceEquals(_expandedFamily, family))
        {
            Shades.Clear();
            for (var index = 0; index < family.Shades.Count; index++)
                Shades.Add(CreateColorSwatch(family.Shades[index], family.GetShadeName(index)));
            _expandedFamily = family;
            OnPropertyChanged(nameof(AreShadesVisible));
            OnPropertyChanged(nameof(ExpandedFamily));
        }
        _apply(family.DefaultShade);
    }

    private void Collapse()
    {
        Shades.Clear();
        _expandedFamily = null;
        OnPropertyChanged(nameof(AreShadesVisible));
        OnPropertyChanged(nameof(ExpandedFamily));
    }

    private ColorSwatchViewModel CreateColorSwatch(ColorEnum color, string name) =>
        new(color, name, new RelayCommand(() => _apply(color)));
}
