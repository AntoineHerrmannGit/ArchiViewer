using System.Windows;

namespace ArchiViewer;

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
