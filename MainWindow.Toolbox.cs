using ArchiViewer.Shapes;
using System.Windows;

namespace ArchiViewer;

public partial class MainWindow
{
    private void AddRectangle_Click(object sender, RoutedEventArgs e) => AddNode(DiagramShapeKind.Rectangle);
    private void AddEllipse_Click(object sender, RoutedEventArgs e) => AddNode(DiagramShapeKind.Ellipse);
    private void AddDiamond_Click(object sender, RoutedEventArgs e) => AddNode(DiagramShapeKind.Diamond);
    private void AddText_Click(object sender, RoutedEventArgs e) => AddNode(DiagramShapeKind.Text);
}
