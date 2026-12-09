using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ArchiViewer.Presentation.Documents;
using ArchiViewer.Presentation.Shell;
using ArchiViewer.Settings;

namespace ArchiViewer.UI.Views.Documents;

/// <summary>
/// Onglets des documents et canevas de l’onglet actif (lié à MainWindowViewModel).
/// Comme dans Visual Studio, la barre d’onglets se place en haut, à gauche ou à droite ;
/// un clic milieu ferme un onglet.
/// </summary>
public partial class DocumentHostView : UserControl
{
    public DocumentHostView() => InitializeComponent();

    private MainWindowViewModel? Shell => DataContext as MainWindowViewModel;

    private void Tab_PreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle || sender is not ListBoxItem { DataContext: DocumentViewModel document })
            return;

        document.CloseCommand.Execute(null);
        e.Handled = true;
    }

    private void Tabs_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (Shell is not { } shell)
            return;

        var menu = new ContextMenu();
        if (FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject) is { DataContext: DocumentViewModel document })
        {
            menu.Items.Add(new MenuItem { Header = "_Fermer", Command = document.CloseCommand });
            menu.Items.Add(new Separator());
        }

        var layout = new MenuItem { Header = "_Disposition des onglets" };
        foreach (var item in CreateTabPlacementItems(shell))
            layout.Items.Add(item);
        menu.Items.Add(layout);

        menu.PlacementTarget = Tabs;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen = true;
        e.Handled = true;
    }

    /// <summary>Choix de la position des onglets, la position actuelle étant cochée.</summary>
    public static IEnumerable<MenuItem> CreateTabPlacementItems(MainWindowViewModel shell) =>
        new[]
        {
            (DocumentTabPlacement.Top, "Placer les onglets en _haut"),
            (DocumentTabPlacement.Left, "Placer les onglets à _gauche"),
            (DocumentTabPlacement.Right, "Placer les onglets à _droite")
        }.Select(choice => new MenuItem
        {
            Header = choice.Item2,
            IsChecked = shell.TabPlacement == choice.Item1,
            Command = shell.SetTabPlacementCommand,
            CommandParameter = choice.Item1
        });

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
                return match;
            current = current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current);
        }
        return null;
    }
}
