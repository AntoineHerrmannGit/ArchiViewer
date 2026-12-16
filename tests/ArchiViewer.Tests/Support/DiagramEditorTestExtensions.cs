using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Editing;
using ArchiViewer.Geometry.Primitives;

namespace ArchiViewer.Tests.Support;

/// <summary>Ajout rapide d’une forme d’un type donné, avec ses valeurs par défaut, comme le fait la boîte à outils.</summary>
public static class DiagramEditorTestExtensions
{
    public static DiagramNode AddShape(
        this DiagramEditor editor, DiagramShapeKind shape, Point2D center, Size2D canvasSize, string title = "Nouvelle forme") =>
        editor.AddNode(DiagramNodeFactory.Create(shape, title), center, canvasSize, cascade: true);
}
