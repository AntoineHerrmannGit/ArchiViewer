using Models.Colors;
using Models.Shapes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ArchiViewer;

public partial class MainWindow
{
    private void DarkModeMenuItem_Click(object sender, RoutedEventArgs e)
    {
        _isDarkMode = !_isDarkMode;
        DarkModeMenuItem.IsChecked = _isDarkMode;
        ApplyTheme();
        UpdateSelection();
        StatusText.Text = _isDarkMode ? "Mode sombre activé" : "Mode clair activé";
    }

    private void TipsMenuItem_Click(object sender, RoutedEventArgs e) => TipsPopup.IsOpen = true;

    private void CloseTipsPopup_Click(object sender, RoutedEventArgs e) => TipsPopup.IsOpen = false;

    private void ApplyTheme()
    {
        SetThemeBrush("Accent", _isDarkMode ? "#635BFF" : "#557665");
        SetThemeBrush("ThemeWindowBrush", _isDarkMode ? "#111824" : "#F7F5EF");
        SetThemeBrush("ThemeSurfaceBrush", _isDarkMode ? "#1C2634" : "#FFFEF9");
        SetThemeBrush("ThemeCanvasSurfaceBrush", _isDarkMode ? "#121B27" : "#FBF9F3");
        SetThemeBrush("ThemePrimaryTextBrush", _isDarkMode ? "#E8EDF5" : "#303B35");
        SetThemeBrush("ThemeSecondaryTextBrush", _isDarkMode ? "#A7B3C4" : "#6E7D73");
        SetThemeBrush("ThemeControlBackgroundBrush", _isDarkMode ? "#2A3647" : "#EFF2EC");
        SetThemeBrush("ThemeControlForegroundBrush", _isDarkMode ? "#E8EDF5" : "#34443A");
        SetThemeBrush("ThemeInputBackgroundBrush", _isDarkMode ? "#242F3E" : "#FFFEFA");
        SetThemeBrush("ThemeControlBorderBrush", _isDarkMode ? "#3A485C" : "#D9E1D8");
        SetThemeBrush("ThemeSeparatorBrush", _isDarkMode ? "#303C4D" : "#E8E9E1");
        SetThemeBrush("ThemeSplitterBrush", _isDarkMode ? "#39475B" : "#D4DDD5");
        SetThemeBrush("ThemeStatusBrush", _isDarkMode ? "#18212D" : "#F0F1E9");
        SetThemeBrush("ThemeControlHoverBrush", _isDarkMode ? "#354256" : "#E2EBE2");
        SetThemeBrush("ThemeItemHoverBrush", _isDarkMode ? "#2A3647" : "#EEF2EB");
        SetThemeBrush("ThemeItemSelectedBrush", _isDarkMode ? "#35455B" : "#DDE9DF");
        SetThemeBrush("ThemeSidebarBrush", _isDarkMode ? "#152238" : "#E9EFE8");
        SetThemeBrush("ThemeSidebarTextBrush", _isDarkMode ? "#B4C0D2" : "#708075");
        SetThemeBrush("ThemeSidebarButtonBackgroundBrush", _isDarkMode ? "#1D2B42" : "#F7F8F2");
        SetThemeBrush("ThemeSidebarButtonForegroundBrush", _isDarkMode ? "#E5ECF7" : "#34443A");
        SetThemeBrush("ThemeSidebarButtonBorderBrush", _isDarkMode ? "#32415B" : "#D4DED4");
        SetThemeBrush("ThemeSidebarButtonHoverBrush", _isDarkMode ? "#2B3C58" : "#E3ECE4");
        SetThemeBrush("ThemeSidebarButtonHoverBorderBrush", _isDarkMode ? "#52688B" : "#C4D4C7");
        SetThemeBrush("ThemeSidebarButtonPressedBrush", _isDarkMode ? "#354A6B" : "#D9E5DA");
        SetThemeBrush("ThemeSidebarButtonActiveBrush", _isDarkMode ? "#E8E7FF" : "#DDE9DF");
        SetThemeBrush("ThemeSidebarButtonResetBrush", _isDarkMode ? "#1D2B42" : "#F7F8F2");
        Resources["GridBrush"] = CreateGridBrush(_isDarkMode);
        ConnectButton.Background = GetThemeBrush(_connectionMode
            ? "ThemeSidebarButtonActiveBrush"
            : "ThemeSidebarButtonResetBrush");

        var accent = GetAccentBrush();
        foreach (var handles in _edgeControlHandles.Values)
        {
            handles.First.Stroke = accent;
            handles.Second.Stroke = accent;
        }
        foreach (var handle in _edgeManhattanHandles.Values)
            handle.Stroke = accent;
        if (_marqueeRectangle is not null)
        {
            var accentColor = GetAccentColor();
            _marqueeRectangle.Fill = new SolidColorBrush(Color.FromArgb(35, accentColor.R, accentColor.G, accentColor.B));
            _marqueeRectangle.Stroke = accent;
        }

        foreach (var node in _document.Nodes)
        {
            if (_nodeElements.TryGetValue(node.Id, out var element) &&
                element is Grid grid &&
                grid.Children[^1] is Border { Child: TextBlock title } titleSurface)
            {
                title.Foreground = GetNodeLabelBrush(node);
                titleSurface.Background = GetNodeLabelSurfaceBrush(node);
            }
        }
        foreach (var edge in _document.Edges)
        {
            if (_edgeLabelElements.TryGetValue(edge.Id, out var label))
                label.Foreground = GetEdgeLabelBrush();
        }
    }

    private Brush GetNodeLabelBrush(DiagramNode node) =>
        node.TextColor is { } textColor
            ? Brush(textColor.ToHex())
            : GetThemeBrush("ThemePrimaryTextBrush");

    private Brush GetEdgeLabelBrush() => Brush(_isDarkMode ? "#CBD5E1" : "#68766D");

    private static void SetThemeBrush(string key, string color) =>
        Application.Current.Resources[key] = Brush(color);

    private static Brush GetThemeBrush(string key) =>
        (Brush)Application.Current.Resources[key];

    private Brush GetAccentBrush() => new SolidColorBrush(GetAccentColor());

    private Color GetAccentColor() =>
        (Color)ColorConverter.ConvertFromString(_isDarkMode ? "#635BFF" : "#557665");

    private static DrawingBrush CreateGridBrush(bool darkMode)
    {
        var background = darkMode ? "#101722" : "#FBF9F3";
        var gridLine = darkMode ? "#1F2A39" : "#EBE9E0";
        var drawing = new DrawingGroup();
        drawing.Children.Add(new GeometryDrawing(
            Brush(background), null, new RectangleGeometry(new Rect(0, 0, 24, 24))));
        drawing.Children.Add(new GeometryDrawing
        {
            Pen = new Pen(Brush(gridLine), 1),
            Geometry = new GeometryGroup
            {
                Children =
                {
                    new LineGeometry(new Point(0, 0), new Point(24, 0)),
                    new LineGeometry(new Point(0, 0), new Point(0, 24))
                }
            }
        });
        return new DrawingBrush(drawing)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 24, 24),
            ViewportUnits = BrushMappingMode.Absolute
        };
    }
}
