using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.ShapeLibrary;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Toolbox;

/// <summary>Boîte à outils : formes, bibliothèques de formes, liens et organisation.</summary>
public sealed class ToolboxViewModel(
    DiagramViewModel diagram,
    LayoutCommand layout,
    IShapeLibraryCatalog libraries,
    ToolboxSections sections)
{
    public DiagramViewModel Diagram { get; } = diagram;

    /// <summary>Menus dépliants (formes de base, bibliothèques), communs à tous les onglets.</summary>
    public ToolboxSections Sections { get; } = sections;

    /// <summary>Modèles de formes des bibliothèques enregistrées.</summary>
    public ShapeLibraryViewModel Libraries { get; } = new(libraries, diagram);

    public IReadOnlyList<Option<EdgeDirection>> DirectionOptions => Labels.Directions;

    public IReadOnlyList<Option<EdgeRouting>> RoutingOptions => Labels.Routings;

    /// <summary>« Optimiser le diagramme » : désactivée tant qu’aucun moteur de mise en page n’est enregistré.</summary>
    public AsyncRelayCommand OptimizeCommand => layout.Command;

    /// <summary>Bouton « Optimiser » : propose le choix du moteur s’il y en a plusieurs.</summary>
    public RelayCommand ChooseOptimizerCommand => layout.ChooseCommand;

    /// <summary>Choix du moteur à afficher (menu sous le bouton).</summary>
    public LayoutCommand Layout => layout;

    public string OptimizeToolTip => layout.ToolTip;

    /// <summary>« Visualiser l’optimisation » : active après une optimisation de l’onglet.</summary>
    public RelayCommand ReplayOptimizationCommand => layout.ReplayCommand;

    public string ReplayToolTip => LayoutCommand.ReplayToolTip;
}
