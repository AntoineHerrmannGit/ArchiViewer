using System.Windows;
using System.Windows.Controls;
using ArchiViewer.Presentation.Replay;

namespace ArchiViewer.UI.Views.Replay;

/// <summary>Vue de la relecture d’une optimisation (DataContext : <see cref="ReplaySession"/>).</summary>
public partial class OptimizationReplayView : UserControl
{
    /// <summary>Règle de lecture du graphique, affichée sous lui.</summary>
    public static string Rule => CostTexts.Rule;

    /// <summary>Légende des courbes en direct, sous le voile « occupé ».</summary>
    public static string LiveCaption =>
        "Une couleur par départ, puis par affinage. " + CostTexts.Rule + " Après le calcul, « Visualiser l’optimisation » rejoue tout.";

    public OptimizationReplayView() => InitializeComponent();

    private void ZoomIn_Click(object sender, RoutedEventArgs e) => (DataContext as ReplaySession)?.ZoomIn();

    private void ZoomOut_Click(object sender, RoutedEventArgs e) => (DataContext as ReplaySession)?.ZoomOut();
}
