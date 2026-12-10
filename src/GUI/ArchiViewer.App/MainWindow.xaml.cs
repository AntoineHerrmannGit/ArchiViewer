using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ArchiViewer.Presentation.Shell;
using ArchiViewer.UI.Views.Documents;

namespace ArchiViewer.App;

/// <summary>Fenêtre principale (liée à MainWindowViewModel) et raccourcis clavier.</summary>
public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _shell;

    public MainWindow(MainWindowViewModel shell)
    {
        InitializeComponent();
        _shell = shell;
        DataContext = shell;
        var import = new MenuItem { Header = "_Importer" };
        foreach (var item in shell.ImportItems)
            import.Items.Add(new MenuItem { Header = item.Header, Command = item.Command });
        FileMenu.Items.Add(import);
        foreach (var item in shell.ExportItems)
            FileMenu.Items.Add(new MenuItem { Header = item.Header, Command = item.Command });
        shell.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.IsStartPageActive))
                UpdateSidePanels();
        };
        UpdateSidePanels();
    }

    private (GridLength Toolbox, GridLength Properties)? _panelWidths;

    /// <summary>
    /// La page d’accueil occupe toute la largeur : la boîte à outils et les propriétés, sans objet, sont masquées,
    /// puis retrouvent leur largeur (même réglée à la souris) quand l’onglet affiche un diagramme.
    /// </summary>
    private void UpdateSidePanels()
    {
        var hide = _shell.IsStartPageActive;
        if (hide == _panelWidths.HasValue)
            return;

        var visibility = hide ? Visibility.Collapsed : Visibility.Visible;
        foreach (var element in new UIElement[] { ToolboxPanel, ToolboxSplitter, PropertiesSplitter, PropertiesPanel })
            element.Visibility = visibility;

        if (hide)
        {
            _panelWidths = (ToolboxColumn.Width, PropertiesColumn.Width);
            foreach (var column in new[] { ToolboxColumn, ToolboxSplitterColumn, PropertiesSplitterColumn, PropertiesColumn })
            {
                column.MinWidth = 0;
                column.Width = new GridLength(0);
            }
        }
        else if (_panelWidths is { } widths)
        {
            ToolboxColumn.Width = widths.Toolbox;
            ToolboxColumn.MinWidth = 155;
            ToolboxSplitterColumn.Width = new GridLength(6);
            PropertiesSplitterColumn.Width = new GridLength(6);
            PropertiesColumn.Width = widths.Properties;
            PropertiesColumn.MinWidth = 220;
            _panelWidths = null;
        }
    }

    /// <summary>
    /// Ctrl+Z annule, Ctrl+Y ou Ctrl+Maj+Z rétablit, Suppr efface la sélection hors des champs de saisie ;
    /// Ctrl+Tab et Ctrl+Maj+Tab changent d’onglet, Ctrl+F4 ferme l’onglet actif ;
    /// Ctrl+N ouvre un nouvel onglet sur la page d’accueil, Ctrl+S enregistre le diagramme de l’onglet actif
    /// (dans son fichier, ou après le choix d’un fichier s’il n’a jamais été enregistré) ;
    /// Ctrl+A sélectionne toutes les formes, sauf dans un champ de saisie (le texte y est sélectionné).
    /// </summary>
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var control = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        if (control && e.Key is Key.Z or Key.Y)
        {
            if (e.Key == Key.Y || shift)
                _shell.Diagram.Redo();
            else
                _shell.Diagram.Undo();
            e.Handled = true;
            return;
        }

        if (control && e.Key == Key.Tab)
        {
            (shift ? _shell.PreviousDocumentCommand : _shell.NextDocumentCommand).Execute(null);
            e.Handled = true;
            return;
        }

        if (control && !shift && e.Key is Key.N or Key.S)
        {
            (e.Key == Key.N ? _shell.NewCommand : _shell.SaveCommand).Execute(null);
            e.Handled = true;
            return;
        }

        if (control && !shift && e.Key == Key.A && Keyboard.FocusedElement is not TextBoxBase)
        {
            _shell.SelectAllCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (control && e.Key == Key.F4)
        {
            _shell.CloseCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (e.Key != Key.Delete || Keyboard.FocusedElement is TextBoxBase or ComboBox || _shell.Diagram.Selection.IsEmpty ||
            _shell.Diagram.IsBusy || _shell.IsStartPageActive)
            return;

        _shell.Diagram.DeleteSelection();
        e.Handled = true;
    }

    private void TabPlacementMenu_SubmenuOpened(object sender, RoutedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, TabPlacementMenu))
            return;
        TabPlacementMenu.Items.Clear();
        foreach (var item in DocumentHostView.CreateTabPlacementItems(_shell))
            TabPlacementMenu.Items.Add(item);
    }

    /// <summary>Mémorise l’onglet actif pour le rouvrir au prochain démarrage.</summary>
    /// <summary>Propose d’enregistrer les diagrammes modifiés ; Annuler garde l’application ouverte.</summary>
    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_shell.ConfirmShutdown())
            e.Cancel = true;
    }

    private void Window_Closed(object? sender, EventArgs e) => _shell.Shutdown();
}
