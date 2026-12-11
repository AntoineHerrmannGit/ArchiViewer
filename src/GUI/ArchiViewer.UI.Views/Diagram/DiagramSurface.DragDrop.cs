using System.Windows;
using ArchiViewer.Presentation.Toolbox;
using ArchiViewer.UI.Views.Rendering;

namespace ArchiViewer.UI.Views.Diagram;

/// <summary>Dépôt d’un modèle de forme glissé depuis la bibliothèque de la boîte à outils.</summary>
public partial class DiagramSurface
{
    private void Scroller_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = DroppedTemplate(e) is not null ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Scroller_Drop(object sender, DragEventArgs e)
    {
        if (DroppedTemplate(e) is not { } item || Diagram is not { } diagram)
            return;

        e.Handled = true;
        item.AddTo(diagram, e.GetPosition(Host).ToPoint2D());
        Focus();
    }

    private ShapeTemplateItemViewModel? DroppedTemplate(DragEventArgs e) =>
        Diagram is { IsEditable: true } && e.Data.GetData(typeof(ShapeTemplateItemViewModel)) is ShapeTemplateItemViewModel item
            ? item
            : null;
}
