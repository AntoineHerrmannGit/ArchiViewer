using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Presentation.Diagram;

namespace ArchiViewer.Tests.Support;

/// <summary>Ajout rapide d’une forme d’un type donné au centre de la vue, comme un clic sur une tuile.</summary>
public static class DiagramViewModelTestExtensions
{
    public static void AddShape(this DiagramViewModel diagram, DiagramShapeKind shape) =>
        diagram.AddNode(DiagramNodeFactory.Create(shape, "Nouvelle forme"));
}
