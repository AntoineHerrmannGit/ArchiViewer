using ArchiViewer.Domain.Styling;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.ShapeLibrary;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Toolbox;

/// <summary>Tuile d’un modèle de forme : un clic l’ajoute au centre de la vue, un glisser-déposer là où on le lâche.</summary>
public sealed class ShapeTemplateItemViewModel
{
    public ShapeTemplateItemViewModel(ShapeTemplate template, string libraryName, DiagramViewModel diagram)
    {
        Template = template;
        LibraryName = libraryName;
        Diagram = diagram;
        AddCommand = new RelayCommand(() => AddTo(Diagram));
    }

    public ShapeTemplate Template { get; }

    public string LibraryName { get; }

    /// <summary>Diagramme de l’onglet dont la boîte à outils affiche cette tuile.</summary>
    public DiagramViewModel Diagram { get; }

    public string Name => Template.Name;

    public string IconData => Template.IconData;

    public string IconColorHex => Template.Color.ToHex();

    public string ToolTip => $"{Template.Name} ({LibraryName}) : cliquer pour l’ajouter, ou glisser sur le diagramme";

    public RelayCommand AddCommand { get; }

    /// <summary>Ajoute l’icône du modèle au centre de la vue, ou à <paramref name="position"/>.</summary>
    public void AddTo(DiagramViewModel diagram, Point2D? position = null) =>
        diagram.AddNode(Template.CreateNode(), position);
}
