using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Properties;

/// <summary>Propriétés du lien sélectionné.</summary>
public sealed class EdgePropertiesViewModel : PanelViewModel
{
    private readonly DiagramViewModel _diagram;
    private Guid _edgeId;
    private string _label = string.Empty;
    private LineStyle _strokeStyle;
    private Guid _sourceId;
    private Guid _targetId;
    private EdgeDirection _direction;
    private EdgeRouting _routing;
    private int _bendCount = 1;
    private IReadOnlyList<Option<Guid>> _nodeOptions = [];

    public EdgePropertiesViewModel(DiagramViewModel diagram)
    {
        _diagram = diagram;
        StrokeColor = new ColorPaletteViewModel(false, ApplyStrokeColor);
        ResetSplineCommand = new RelayCommand(ResetSpline);
        ResetManhattanCommand = new RelayCommand(ResetManhattan);
        DeleteCommand = new RelayCommand(() => _diagram.DeleteSelection());
    }

    public IReadOnlyList<Option<LineStyle>> StrokeStyleOptions => Labels.LineStyles;
    public IReadOnlyList<Option<EdgeDirection>> DirectionOptions => Labels.Directions;
    public IReadOnlyList<Option<EdgeRouting>> RoutingOptions => Labels.Routings;
    public IReadOnlyList<Option<int>> BendCountOptions => Labels.ManhattanBends;

    public ColorPaletteViewModel StrokeColor { get; }

    public RelayCommand ResetSplineCommand { get; }
    public RelayCommand ResetManhattanCommand { get; }
    public RelayCommand DeleteCommand { get; }

    /// <summary>Formes proposées comme source ou cible.</summary>
    public IReadOnlyList<Option<Guid>> NodeOptions
    {
        get => _nodeOptions;
        private set => SetProperty(ref _nodeOptions, value);
    }

    public string Label
    {
        get => _label;
        set => Edit(ref _label, value ?? string.Empty, label =>
        {
            _diagram.Editor.SetEdgeLabel(_edgeId, label, coalesceTextInput: true);
            _diagram.AfterEdit(textInput: true);
        });
    }

    public LineStyle StrokeStyle
    {
        get => _strokeStyle;
        set => Edit(ref _strokeStyle, value, style => Apply(() => _diagram.Editor.SetEdgeStrokeStyle(_edgeId, style)));
    }

    public Guid SourceId
    {
        get => _sourceId;
        set => Edit(ref _sourceId, value, _ => ChangeEndpoints());
    }

    /// <summary>Cible du lien.</summary>
    public Guid TargetId
    {
        get => _targetId;
        set => Edit(ref _targetId, value, _ => ChangeEndpoints());
    }

    public EdgeDirection Direction
    {
        get => _direction;
        set => Edit(ref _direction, value, direction =>
        {
            if (_diagram.TrySetEdgeDirection(_edgeId, direction))
                _diagram.AfterEdit();
            Refresh();
        });
    }

    public EdgeRouting Routing
    {
        get => _routing;
        set => Edit(ref _routing, value, routing => Apply(() => _diagram.Editor.SetEdgeRouting(_edgeId, routing)));
    }

    public int ManhattanBendCount
    {
        get => _bendCount;
        set => Edit(ref _bendCount, value, count => Apply(() => _diagram.Editor.SetManhattanBendCount(_edgeId, count)));
    }

    /// <summary>Outils de la spline (lien en courbe spline).</summary>
    public bool ShowSplineTools => Routing == EdgeRouting.Spline;

    /// <summary>Outils Manhattan (lien en tracé Manhattan).</summary>
    public bool ShowManhattanTools => Routing == EdgeRouting.Manhattan;

    protected override void OnRefresh()
    {
        var edge = _diagram.GetSelectedEdge();
        IsVisible = edge is not null;
        StrokeColor.SetSelection(edge?.StrokeColor);
        if (edge is null)
            return;

        _edgeId = edge.Id;
        var options = _diagram.Editor.Document.Nodes.Select(node => new Option<Guid>(node.Id, node.Title)).ToList();
        if (!options.SequenceEqual(NodeOptions))
            NodeOptions = options;

        Label = edge.Label;
        StrokeStyle = edge.StrokeStyle;
        SourceId = edge.SourceId;
        TargetId = edge.TargetId;
        Direction = edge.Direction;
        Routing = edge.Routing;
        ManhattanBendCount = edge.ManhattanBendCount;
        OnPropertyChanged(nameof(ShowSplineTools));
        OnPropertyChanged(nameof(ShowManhattanTools));
    }

    private void ChangeEndpoints()
    {
        if (_diagram.GetSelectedEdge() is not { } edge)
            return;

        var candidate = edge.Clone();
        candidate.SourceId = SourceId;
        candidate.TargetId = TargetId;
        var cycle = SourceId == TargetId ? null : _diagram.Editor.FindCycleWith(candidate);
        if (cycle is not null || !_diagram.Editor.SetEdgeEndpoints(edge.Id, SourceId, TargetId))
        {
            Refresh();
            _diagram.Status.Message = cycle is not null
                ? DiagramViewModel.CycleRefusedMessage(cycle)
                : "Un lien doit relier deux formes distinctes";
            return;
        }
        _diagram.AfterEdit();
    }

    private void Apply(Action change)
    {
        change();
        _diagram.AfterEdit();
        Refresh();
    }

    private void ApplyStrokeColor(ColorEnum? color)
    {
        if (color is not { } value || _diagram.GetSelectedEdge() is not { } edge)
            return;

        if (edge.StrokeColor != value)
            Apply(() => _diagram.Editor.SetEdgeStrokeColor(edge.Id, value));
        Refresh();
    }

    private void ResetSpline()
    {
        if (_diagram.GetSelectedEdge() is not { } edge)
            return;

        _diagram.Editor.ResetSpline(edge.Id);
        _diagram.AfterEdit("Point milieu de la spline réinitialisé");
    }

    private void ResetManhattan()
    {
        if (_diagram.GetSelectedEdge() is not { Routing: EdgeRouting.Manhattan } edge)
            return;

        _diagram.Editor.ResetManhattan(edge.Id);
        _diagram.AfterEdit("Tracé Manhattan réinitialisé");
        Refresh();
    }
}
