using Models.Shapes;
using ArchiViewer.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using PathShape = System.Windows.Shapes.Path;
using PolygonShape = System.Windows.Shapes.Polygon;
using ArchiViewer.Colors;
using ArchiViewer.Fillings;

namespace ArchiViewer;

public partial class MainWindow : Window
{
    private const double CanvasInitialWidth = 1800;
    private const double CanvasInitialHeight = 1100;
    private const double CanvasGrowthWidth = 1800;
    private const double CanvasGrowthHeight = 1104;
    private const double CanvasExpansionThreshold = 180;
    private static readonly ColorPaletteFamily[] ColorPaletteFamilies =
    [
        new("Rouge", [ColorEnum.Red100, ColorEnum.Red200, ColorEnum.Red300, ColorEnum.Red400, ColorEnum.Red500]),
        new("Rose", [ColorEnum.Rose100, ColorEnum.Rose200, ColorEnum.Rose300, ColorEnum.Rose400, ColorEnum.Rose500]),
        new("Terre cuite", [ColorEnum.Terracotta100, ColorEnum.Terracotta200, ColorEnum.Terracotta300, ColorEnum.Terracotta400, ColorEnum.Terracotta500]),
        new("Orange", [ColorEnum.Orange100, ColorEnum.Orange200, ColorEnum.Orange300, ColorEnum.Orange400, ColorEnum.Orange500]),
        new("Ambre", [ColorEnum.Amber100, ColorEnum.Amber200, ColorEnum.Amber300, ColorEnum.Amber400, ColorEnum.Amber500]),
        new("Jaune", [ColorEnum.Yellow100, ColorEnum.Yellow200, ColorEnum.Yellow300, ColorEnum.Yellow400, ColorEnum.Yellow500]),
        new("Citron vert", [ColorEnum.Lime100, ColorEnum.Lime200, ColorEnum.Lime300, ColorEnum.Lime400, ColorEnum.Lime500]),
        new("Vert", [ColorEnum.Sage100, ColorEnum.Sage200, ColorEnum.Sage300, ColorEnum.Sage400, ColorEnum.Sage500]),
        new("Bleu sarcelle", [ColorEnum.Teal100, ColorEnum.Teal200, ColorEnum.Teal300, ColorEnum.Teal400, ColorEnum.Teal500]),
        new("Cyan", [ColorEnum.Cyan100, ColorEnum.Cyan200, ColorEnum.Cyan300, ColorEnum.Cyan400, ColorEnum.Cyan500]),
        new("Bleu brume", [ColorEnum.Blue100, ColorEnum.Blue200, ColorEnum.Blue300, ColorEnum.Blue400, ColorEnum.Blue500]),
        new("Indigo", [ColorEnum.Indigo100, ColorEnum.Indigo200, ColorEnum.Indigo300, ColorEnum.Indigo400, ColorEnum.Indigo500]),
        new("Lavande", [ColorEnum.Lavender100, ColorEnum.Lavender200, ColorEnum.Lavender300, ColorEnum.Lavender400, ColorEnum.Lavender500]),
        new("Violet", [ColorEnum.Purple100, ColorEnum.Purple200, ColorEnum.Purple300, ColorEnum.Purple400, ColorEnum.Purple500]),
        new("Graphite", [ColorEnum.Graphite100, ColorEnum.Graphite200, ColorEnum.Graphite300, ColorEnum.Graphite400, ColorEnum.Graphite500])
    ];
    private readonly Dictionary<ColorPaletteTarget, UniformGrid> _colorPaletteShadeRows = [];
    private readonly DiagramHistory _history = new();
    private readonly DiagramFileService _fileService = new();
    private readonly UserSettingsService _userSettingsService = new();
    private readonly DispatcherTimer _textEditHistoryTimer = new()
    {
        Interval = TimeSpan.FromMilliseconds(750)
    };

    private DiagramDocument _document = new();
    private UserSettings _userSettings = new();
    private FontFamily _diagramFontFamily = new("Segoe UI");
    private string? _currentFile;
    private DiagramNode? _selectedNode;
    private readonly HashSet<Guid> _selectedNodeIds = [];
    private DiagramNode? _connectionSource;
    private bool _connectionMode;
    private bool _isHandMode = false;
    private bool _isPanningDiagram;
    private Point _panLastPosition;
    private FrameworkElement? _draggedElement;
    private TextBox? _editingTitleInput;
    private DiagramNode? _editingTitleNode;
    private string _editingTitleOriginalText = string.Empty;
    private Point _dragStart;
    private Dictionary<Guid, Point> _dragStartPositions = [];
    private bool _dragMoved;
    private bool _isMarqueeSelecting;
    private Point _marqueeStart;
    private Rectangle? _marqueeRectangle;
    private bool _updatingProperties;
    private bool _isRestoringHistory;
    private bool _isDarkMode;
    private double _zoom = 1;
    private bool _canvasNavigationReady;
    private bool _isExpandingCanvas;
    private readonly ScaleTransform _zoomTransform = new(1, 1);
    private readonly Dictionary<Guid, FrameworkElement> _nodeElements = [];
    private readonly Dictionary<Guid, PathShape> _edgeElements = [];
    private readonly Dictionary<Guid, TextBlock> _edgeLabelElements = [];
    private readonly Dictionary<Guid, (Ellipse First, Ellipse Second)> _edgeControlHandles = [];
    private readonly Dictionary<Guid, Ellipse> _edgeManhattanHandles = [];
    private readonly Dictionary<Guid, (PolygonShape Start, List<PolygonShape> Ends)> _edgeArrowheads = [];
    private readonly Dictionary<Guid, DiagramNode> _nodesById = [];
    private readonly Dictionary<Guid, List<DiagramEdge>> _edgesByNodeId = [];
    private readonly HashSet<Guid> _updatedEdgeIds = [];
    private readonly Dictionary<Guid, (byte[] Data, BitmapImage Bitmap)> _decodedImageCache = [];
    private DiagramEdge? _selectedEdge;
    private EdgeControlHandle? _draggedControlHandle;
    private Ellipse? _draggedControlElement;
    private DiagramEdge? _draggedEdgeLabel;
    private TextBlock? _draggedEdgeLabelElement;
    private Point _edgeLabelDragStart;
    private double _edgeLabelStartAlong;
    private double _edgeLabelStartPerpendicular;
    private bool _edgeLabelMoved;
    private Point _controlDragStart;
    private bool _controlPointMoved;

    public MainWindow()
    {
        InitializeComponent();
        LoadUserSettings();
        ApplyUserSettings(_userSettings, refreshDiagram: false);
        _textEditHistoryTimer.Tick += (_, _) =>
        {
            _textEditHistoryTimer.Stop();
            _history.EndTextInputCoalescing();
        };
        FillInput.ItemsSource = Enum.GetValues<FillingStyle>();
        GroupFillInput.ItemsSource = Enum.GetValues<FillingStyle>();
        BuildColorPalettes();
        FillInput.SelectedItem = FillingStyle.Solid;
        DiagramCanvas.LayoutTransform = _zoomTransform;
        UpdateInteractionModeVisuals();
        RenderDocument();
        UpdateSelection();
        ResetHistory();
        WireViewEvents();
        RestoreLastDocument();
    }

    private enum ColorPaletteTarget
    {
        ShapeFill,
        ShapeText,
        ShapeBorder,
        Edge,
        GroupFill,
        GroupText,
        GroupBorder
    }

    private sealed record ColorPaletteFamily(string Name, ColorEnum[] Shades);

    private readonly record struct ColorPaletteSwatch(ColorPaletteTarget Target, ColorEnum Color);

    private readonly record struct DefaultTextSwatch(ColorPaletteTarget Target);

    private readonly record struct ColorPaletteFamilySwatch(ColorPaletteTarget Target, ColorPaletteFamily Family);

    private sealed record EdgeControlHandle(DiagramEdge Edge, int Index);

}
