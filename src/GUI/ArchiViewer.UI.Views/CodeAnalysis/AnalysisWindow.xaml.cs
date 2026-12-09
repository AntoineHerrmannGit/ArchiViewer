using System.Windows;
using ArchiViewer.Presentation.CodeAnalysis;

namespace ArchiViewer.UI.Views.CodeAnalysis;

/// <summary>Dialogue « Analyser du code » (lié à AnalysisDialogViewModel).</summary>
public partial class AnalysisWindow : Window
{
    public AnalysisWindow(AnalysisDialogViewModel analysis)
    {
        InitializeComponent();
        DataContext = analysis;
        Loaded += (_, _) =>
        {
            SourceBox.Focus();
            SourceBox.CaretIndex = SourceBox.Text.Length;
        };
    }

    private void Analyze_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not AnalysisDialogViewModel analysis)
            return;

        if (analysis.TryAccept() is { } message)
        {
            MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
    }
}
