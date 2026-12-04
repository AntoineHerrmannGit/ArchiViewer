using System.Windows.Controls;

namespace ArchiViewer;

public partial class MainWindow
{
    private Button ConnectButton => Toolbox.ConnectButton;
    private Button GroupButton => Toolbox.GroupButton;
    private Button UngroupButton => Toolbox.UngroupButton;
    private Button OptimizeButton => Toolbox.OptimizeButton;
    private ComboBox NewEdgeDirectionInput => Toolbox.NewEdgeDirectionInput;
    private ComboBox NewEdgeRoutingInput => Toolbox.NewEdgeRoutingInput;

    private ScrollViewer DiagramScrollViewer => DiagramSurface.DiagramScrollViewer;
    private Canvas DiagramCanvas => DiagramSurface.DiagramCanvas;
    private Button InteractionModeButton => DiagramSurface.InteractionModeButton;
    private TextBlock ZoomText => DiagramSurface.ZoomText;

    private TextBlock PropertiesModeTitle => PropertiesPane.PropertiesModeTitle;
    private TextBlock EmptyProperties => PropertiesPane.EmptyProperties;
    private StackPanel ShapePropertiesPanel => PropertiesPane.ShapePropertiesPanel;
    private TextBox TitleInput => PropertiesPane.TitleInput;
    private ComboBox ShapeInput => PropertiesPane.ShapeInput;
    private StackPanel TextLayoutProperties => PropertiesPane.TextLayoutProperties;
    private ComboBox TextAlignmentInput => PropertiesPane.TextAlignmentInput;
    private StackPanel ShapeFillProperties => PropertiesPane.ShapeFillProperties;
    private ComboBox FillInput => PropertiesPane.FillInput;
    private StackPanel FillColorPalette => PropertiesPane.FillColorPalette;
    private StackPanel TextColorPalette => PropertiesPane.TextColorPalette;
    private StackPanel ShapeBorderProperties => PropertiesPane.ShapeBorderProperties;
    private ComboBox BorderStyleInput => PropertiesPane.BorderStyleInput;
    private StackPanel BorderColorPalette => PropertiesPane.BorderColorPalette;
    private Slider ThicknessInput => PropertiesPane.ThicknessInput;
    private StackPanel ShapeImageProperties => PropertiesPane.ShapeImageProperties;
    private Button RemoveImageButton => PropertiesPane.RemoveImageButton;
    private TextBlock ImageHint => PropertiesPane.ImageHint;
    private StackPanel LayerPropertiesPanel => PropertiesPane.LayerPropertiesPanel;
    private ComboBox LayerInput => PropertiesPane.LayerInput;
    private StackPanel EdgePropertiesPanel => PropertiesPane.EdgePropertiesPanel;
    private TextBox EdgeLabelInput => PropertiesPane.EdgeLabelInput;
    private StackPanel EdgeColorPalette => PropertiesPane.EdgeColorPalette;
    private ComboBox EdgeStrokeStyleInput => PropertiesPane.EdgeStrokeStyleInput;
    private ComboBox EdgeSourceInput => PropertiesPane.EdgeSourceInput;
    private TextBlock EdgeTargetTitle => PropertiesPane.EdgeTargetTitle;
    private ComboBox EdgeTargetInput => PropertiesPane.EdgeTargetInput;
    private TextBlock EdgeTargetsSummary => PropertiesPane.EdgeTargetsSummary;
    private TextBlock EdgeMergeHint => PropertiesPane.EdgeMergeHint;
    private ComboBox EdgeDirectionInput => PropertiesPane.EdgeDirectionInput;
    private ComboBox EdgeRoutingInput => PropertiesPane.EdgeRoutingInput;
    private TextBlock EdgeSplineHint => PropertiesPane.EdgeSplineHint;
    private Button ResetSplineButton => PropertiesPane.ResetSplineButton;
    private TextBlock EdgeManhattanHint => PropertiesPane.EdgeManhattanHint;
    private ComboBox EdgeManhattanBendInput => PropertiesPane.EdgeManhattanBendInput;
    private Button ResetManhattanPointButton => PropertiesPane.ResetManhattanPointButton;
    private StackPanel GroupPropertiesPanel => PropertiesPane.GroupPropertiesPanel;
    private TextBlock GroupSummary => PropertiesPane.GroupSummary;
    private ComboBox GroupFillInput => PropertiesPane.GroupFillInput;
    private StackPanel GroupFillColorPalette => PropertiesPane.GroupFillColorPalette;
    private StackPanel GroupTextColorPalette => PropertiesPane.GroupTextColorPalette;
    private StackPanel GroupBorderColorPalette => PropertiesPane.GroupBorderColorPalette;
    private ComboBox GroupBorderStyleInput => PropertiesPane.GroupBorderStyleInput;
    private Button PropertyUngroupButton => PropertiesPane.PropertyUngroupButton;

    private void WireViewEvents()
    {
        Toolbox.AddRectangleButton.Click += AddRectangle_Click;
        Toolbox.AddEllipseButton.Click += AddEllipse_Click;
        Toolbox.AddDiamondButton.Click += AddDiamond_Click;
        Toolbox.AddTextButton.Click += AddText_Click;
        ConnectButton.Click += Connect_Click;
        GroupButton.Click += Group_Click;
        UngroupButton.Click += Ungroup_Click;
        OptimizeButton.Click += OptimizeDiagram_Click;
        Toolbox.DeleteSelectionButton.Click += Delete_Click;

        DiagramCanvas.MouseLeftButtonDown += Canvas_MouseLeftButtonDown;
        DiagramCanvas.MouseMove += Canvas_MouseMove;
        DiagramCanvas.MouseLeftButtonUp += Canvas_MouseLeftButtonUp;
        DiagramScrollViewer.PreviewMouseWheel += Canvas_PreviewMouseWheel;
        DiagramScrollViewer.PreviewMouseLeftButtonDown += Diagram_PreviewMouseLeftButtonDown;
        DiagramScrollViewer.PreviewMouseMove += Diagram_PreviewMouseMove;
        DiagramScrollViewer.PreviewMouseLeftButtonUp += Diagram_PreviewMouseLeftButtonUp;
        DiagramScrollViewer.ScrollChanged += DiagramScrollViewer_ScrollChanged;
        InteractionModeButton.Click += InteractionMode_Click;
        DiagramSurface.ZoomInButton.Click += ZoomIn_Click;
        DiagramSurface.ZoomOutButton.Click += ZoomOut_Click;
        DiagramSurface.RecenterButton.Click += Recenter_Click;
        DiagramSurface.FitButton.Click += ResetZoom_Click;

        TitleInput.TextChanged += Properties_Changed;
        LayerInput.SelectionChanged += LayerInput_SelectionChanged;
        ShapeInput.SelectionChanged += Properties_Changed;
        TextAlignmentInput.SelectionChanged += Properties_Changed;
        FillInput.SelectionChanged += Properties_Changed;
        BorderStyleInput.SelectionChanged += Properties_Changed;
        ThicknessInput.ValueChanged += ThicknessInput_ValueChanged;
        PropertiesPane.ChooseImageButton.Click += ChooseImage_Click;
        RemoveImageButton.Click += RemoveImage_Click;

        EdgeLabelInput.TextChanged += EdgeProperties_Changed;
        EdgeStrokeStyleInput.SelectionChanged += EdgeProperties_Changed;
        EdgeSourceInput.SelectionChanged += EdgeProperties_Changed;
        EdgeTargetInput.SelectionChanged += EdgeProperties_Changed;
        EdgeDirectionInput.SelectionChanged += EdgeProperties_Changed;
        EdgeRoutingInput.SelectionChanged += EdgeProperties_Changed;
        EdgeManhattanBendInput.SelectionChanged += EdgeProperties_Changed;
        ResetSplineButton.Click += ResetSplineControls_Click;
        ResetManhattanPointButton.Click += ResetManhattanPoint_Click;
        PropertiesPane.DeleteEdgeButton.Click += Delete_Click;

        GroupFillInput.SelectionChanged += GroupProperties_Changed;
        GroupBorderStyleInput.SelectionChanged += GroupProperties_Changed;
        PropertyUngroupButton.Click += Ungroup_Click;
        PropertiesPane.DeleteGroupButton.Click += Delete_Click;
    }
}
