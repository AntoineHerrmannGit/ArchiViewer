using System.Windows;

namespace ArchiViewer.App;

/// <summary>Erreur inattendue : type, message et détails ; fermer arrête l’application.</summary>
public partial class ExceptionWindow : Window
{
    public ExceptionWindow(Exception exception)
    {
        InitializeComponent();
        ExceptionSummary.Text = $"{exception.GetType().FullName}: {exception.Message}";
        ExceptionDetails.Text = exception.ToString();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
