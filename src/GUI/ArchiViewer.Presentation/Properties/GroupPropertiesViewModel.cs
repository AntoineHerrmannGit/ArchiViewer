using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Domain.Styling;
using ArchiViewer.Presentation.Diagram;
using ArchiViewer.Presentation.Infrastructure;
using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Properties;

/// <summary>Propriétés communes des formes d’un groupe (valeur vide si elles diffèrent).</summary>
public sealed class GroupPropertiesViewModel : PanelViewModel
{
    private readonly DiagramViewModel _diagram;
    private string _summary = string.Empty;
    private FillingStyle? _filling;
    private LineStyle? _borderStyle;

    public GroupPropertiesViewModel(DiagramViewModel diagram)
    {
        _diagram = diagram;
        FillColor = new ColorPaletteViewModel(false, color => ApplyColor(color, node => node.FillColor, _diagram.Editor.SetFillColor));
        BorderColor = new ColorPaletteViewModel(false, color => ApplyColor(color, node => node.BorderColor, _diagram.Editor.SetBorderColor));
        TextColor = new ColorPaletteViewModel(true, ApplyTextColor);
        UngroupCommand = new RelayCommand(() => _diagram.UngroupSelection());
        DeleteCommand = new RelayCommand(() => _diagram.DeleteSelection());
    }

    public IReadOnlyList<Option<FillingStyle>> FillingOptions => Labels.Fillings;
    public IReadOnlyList<Option<LineStyle>> BorderStyleOptions => Labels.LineStyles;

    public ColorPaletteViewModel FillColor { get; }
    public ColorPaletteViewModel BorderColor { get; }
    public ColorPaletteViewModel TextColor { get; }

    public RelayCommand UngroupCommand { get; }
    public RelayCommand DeleteCommand { get; }

    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    /// <summary>Remplissage commun ; null si les formes diffèrent.</summary>
    public FillingStyle? Filling
    {
        get => _filling;
        set => Edit(ref _filling, value, filling =>
        {
            if (filling is { } style)
                Apply(nodes => _diagram.Editor.SetFilling(nodes, style));
        });
    }

    /// <summary>Style de contour commun ; null si les formes diffèrent.</summary>
    public LineStyle? BorderStyle
    {
        get => _borderStyle;
        set => Edit(ref _borderStyle, value, borderStyle =>
        {
            if (borderStyle is { } style)
                Apply(nodes => _diagram.Editor.SetBorderStyle(nodes, style));
        });
    }

    protected override void OnRefresh()
    {
        var nodes = _diagram.GetSelectedGroup();
        IsVisible = nodes.Count > 0 && _diagram.Selection.EdgeId is null;
        if (nodes.Count == 0)
        {
            FillColor.SetSelection(null);
            BorderColor.SetSelection(null);
            TextColor.SetSelection(null);
            return;
        }

        Summary = $"{nodes.Count} formes groupées — déplacées et modifiées ensemble.";
        Filling = Common(nodes, node => node.Filling);
        BorderStyle = Common(nodes, node => node.BorderStyle);
        FillColor.SetSelection(Common(nodes, node => node.FillColor));
        BorderColor.SetSelection(Common(nodes, node => node.BorderColor));
        var firstTextColor = nodes[0].TextColor;
        var textColorIsCommon = nodes.All(node => node.TextColor == firstTextColor);
        TextColor.SetSelection(textColorIsCommon ? firstTextColor : null, themeColorSelected: textColorIsCommon && firstTextColor is null);
    }

    private static T? Common<T>(IReadOnlyList<DiagramNode> nodes, Func<DiagramNode, T> value) where T : struct
    {
        var first = value(nodes[0]);
        return nodes.All(node => EqualityComparer<T>.Default.Equals(value(node), first)) ? first : null;
    }

    private void Apply(Action<IReadOnlyList<Guid>> change)
    {
        var nodeIds = _diagram.GetSelectedGroup().Select(node => node.Id).ToList();
        if (nodeIds.Count == 0)
            return;

        change(nodeIds);
        _diagram.AfterEdit();
    }

    private void ApplyColor(ColorEnum? color, Func<DiagramNode, ColorEnum> current, Action<IEnumerable<Guid>, ColorEnum> apply)
    {
        if (color is not { } value)
            return;

        if (_diagram.GetSelectedGroup().Any(node => current(node) != value))
            Apply(nodes => apply(nodes, value));
        Refresh();
    }

    private void ApplyTextColor(ColorEnum? color)
    {
        if (_diagram.GetSelectedGroup().Any(node => node.TextColor != color))
            Apply(nodes => _diagram.Editor.SetTextColor(nodes, color));
        Refresh();
    }
}
