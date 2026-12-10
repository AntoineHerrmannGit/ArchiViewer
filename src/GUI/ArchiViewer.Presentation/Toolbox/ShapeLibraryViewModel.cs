using ArchiViewer.Presentation.Diagram;
using ArchiViewer.ShapeLibrary;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Toolbox;

/// <summary>
/// Menu « Bibliothèques de formes » de la boîte à outils : modèles de formes regroupés par bibliothèque, avec recherche.
/// Le menu et chaque bibliothèque sont repliés par défaut.
/// </summary>
public sealed class ShapeLibraryViewModel : ObservableObject
{
    private readonly IReadOnlyList<ShapeLibraryGroupViewModel> _all;
    private IReadOnlyList<ShapeLibraryGroupViewModel> _groups;
    private string _searchText = string.Empty;
    private bool _isOpen;

    public ShapeLibraryViewModel(IShapeLibraryCatalog catalog, DiagramViewModel diagram)
    {
        _all = catalog.Libraries
            .Select(library => new ShapeLibraryGroupViewModel(
                library.Name,
                library.Templates.Select(template => new ShapeTemplateItemViewModel(template, library.Name, diagram)).ToArray()))
            .Where(group => group.Items.Count > 0)
            .ToArray();
        _groups = _all;
    }

    /// <summary>Bibliothèques visibles : toutes sans recherche, sinon celles qui ont au moins un modèle trouvé.</summary>
    public IReadOnlyList<ShapeLibraryGroupViewModel> Groups
    {
        get => _groups;
        private set
        {
            if (SetProperty(ref _groups, value))
                OnPropertyChanged(nameof(HasNoMatch));
        }
    }

    /// <summary>Menu déplié (replié par défaut).</summary>
    public bool IsOpen
    {
        get => _isOpen;
        set => SetProperty(ref _isOpen, value);
    }

    /// <summary>Vrai s’il existe des bibliothèques.</summary>
    public bool HasLibraries => _all.Count > 0;

    /// <summary>Vrai si la recherche ne trouve aucun modèle.</summary>
    public bool HasNoMatch => HasLibraries && Groups.Count == 0;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
                Groups = Filter(_searchText);
        }
    }

    private IReadOnlyList<ShapeLibraryGroupViewModel> Filter(string search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return _all;

        return _all
            .Select(group => new ShapeLibraryGroupViewModel(
                group.Name, group.Items.Where(item => item.Template.Matches(search, item.LibraryName)).ToArray(), isExpanded: true))
            .Where(group => group.Items.Count > 0)
            .ToArray();
    }
}
