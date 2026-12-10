using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Toolbox;

/// <summary>
/// Menus dépliants de la boîte à outils, partagés par tous les onglets : un menu replié le reste quand on change
/// d’onglet. Tous sont repliés au départ.
/// </summary>
public sealed class ToolboxSections : ObservableObject
{
    private bool _areBasicShapesOpen;
    private bool _areLibrariesOpen;

    /// <summary>Menu « Formes de base ».</summary>
    public bool AreBasicShapesOpen
    {
        get => _areBasicShapesOpen;
        set => SetProperty(ref _areBasicShapesOpen, value);
    }

    /// <summary>Menu « Bibliothèques de formes ».</summary>
    public bool AreLibrariesOpen
    {
        get => _areLibrariesOpen;
        set => SetProperty(ref _areLibrariesOpen, value);
    }
}
