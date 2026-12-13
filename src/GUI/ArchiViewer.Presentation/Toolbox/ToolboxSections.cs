using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiViewer.Presentation.Toolbox;

/// <summary>
/// Menu dépliant « Formes » de la boîte à outils, partagé par tous les onglets : replié, il le reste quand on change
/// d’onglet. Il est ouvert au départ.
/// </summary>
public sealed class ToolboxSections : ObservableObject
{
    private bool _areShapesOpen = true;

    /// <summary>Menu « Formes » : formes de base et bibliothèques.</summary>
    public bool AreShapesOpen
    {
        get => _areShapesOpen;
        set => SetProperty(ref _areShapesOpen, value);
    }
}
