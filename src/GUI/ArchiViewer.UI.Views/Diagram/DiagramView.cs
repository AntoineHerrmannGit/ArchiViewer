using System.Windows;
using System.Windows.Input;
using ArchiViewer.Presentation.Diagram;

namespace ArchiViewer.UI.Views.Diagram;

/// <summary>Propriétés héritées par les éléments du canevas.</summary>
public static class DiagramView
{
    /// <summary>ViewModel du canevas, accessible aux formes et aux liens.</summary>
    public static readonly DependencyProperty DiagramProperty = DependencyProperty.RegisterAttached(
        "Diagram", typeof(DiagramViewModel), typeof(DiagramView),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Curseur des formes : déplacement, main ou croix selon le mode.</summary>
    public static readonly DependencyProperty NodeCursorProperty = DependencyProperty.RegisterAttached(
        "NodeCursor", typeof(Cursor), typeof(DiagramView),
        new FrameworkPropertyMetadata(Cursors.SizeAll, FrameworkPropertyMetadataOptions.Inherits));

    public static DiagramViewModel? GetDiagram(DependencyObject element) => (DiagramViewModel?)element.GetValue(DiagramProperty);

    public static void SetDiagram(DependencyObject element, DiagramViewModel? value) => element.SetValue(DiagramProperty, value);

    public static Cursor GetNodeCursor(DependencyObject element) => (Cursor)element.GetValue(NodeCursorProperty);

    public static void SetNodeCursor(DependencyObject element, Cursor value) => element.SetValue(NodeCursorProperty, value);
}
