using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Toolbox;

/// <summary>
/// Bibliothèque affichée dans la boîte à outils, réduite aux modèles qui répondent à la recherche. Repliée par défaut
/// (sauf la première) ; dépliée d’office pendant une recherche, pour montrer les modèles trouvés.
/// </summary>
public sealed class ShapeLibraryGroupViewModel(string name, IReadOnlyList<ShapeTemplateItemViewModel> items, bool isExpanded = false)
    : ObservableObject
{
    private bool _isExpanded = isExpanded;

    public string Name { get; } = name;

    public IReadOnlyList<ShapeTemplateItemViewModel> Items { get; } = items;

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }
}
