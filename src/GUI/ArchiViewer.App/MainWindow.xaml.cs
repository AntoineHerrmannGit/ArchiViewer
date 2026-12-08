using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ArchiViewer.Presentation.Shell;
using ArchiViewer.UI.Views.Diagram;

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
        foreach (var item in shell.ExportItems)
            FileMenu.Items.Add(new MenuItem { Header = item.Header, Command = item.Command });
    }

    public DiagramSurface Surface => DiagramSurface;

    /// <summary>Ctrl+Z annule, Ctrl+Y ou Ctrl+Maj+Z rétablit, Suppr efface la sélection hors des champs de saisie.</summary>
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var control = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        if (control && e.Key is Key.Z or Key.Y)
        {
            if (e.Key == Key.Y || (Keyboard.Modifiers & ModifierKeys.Shift) != 0)
                _shell.Diagram.Redo();
            else
                _shell.Diagram.Undo();
            e.Handled = true;
            return;
        }

        if (e.Key != Key.Delete || Keyboard.FocusedElement is TextBoxBase or ComboBox || _shell.Diagram.Selection.IsEmpty)
            return;

        _shell.Diagram.DeleteSelection();
        e.Handled = true;
    }
}
