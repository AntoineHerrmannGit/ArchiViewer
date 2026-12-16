using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ArchiViewer.Presentation.Replay;

namespace ArchiViewer.UI.Views.Replay;

/// <summary>
/// Graphique de la relecture : en haut, les fautes graves en marches ; en bas, le coût réduit. Une couleur par piste
/// cochée, la piste animée plus épaisse, ★ au bout des pistes retenues, débuts des phases en pointillé (trait plein
/// quand la mesure change), position du lecteur en couleur d’accent. L’info-bulle donne la note de l’image de la piste
/// animée la plus proche de la souris.
/// </summary>
public sealed class CostChartView : FrameworkElement
{
    public static readonly DependencyProperty ChartProperty = DependencyProperty.Register(
        nameof(Chart), typeof(CostChartViewModel), typeof(CostChartView),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnChartChanged));

    public static readonly DependencyProperty AnimatedProperty = DependencyProperty.Register(
        nameof(Animated), typeof(CostSeriesViewModel), typeof(CostChartView),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    private const double Left = 36;
    private const double Right = 14;
    private const double TitleHeight = 16;
    private const double Gap = 8;
    private const double FaultsShare = 0.35;

    public CostChartView()
    {
        ToolTipService.SetInitialShowDelay(this, 0);
        ToolTipService.SetShowDuration(this, 60000);
    }

    public CostChartViewModel? Chart
    {
        get => (CostChartViewModel?)GetValue(ChartProperty);
        set => SetValue(ChartProperty, value);
    }

    /// <summary>Piste animée : son image la plus proche de la souris est décrite dans l’info-bulle.</summary>
    public CostSeriesViewModel? Animated
    {
        get => (CostSeriesViewModel?)GetValue(AnimatedProperty);
        set => SetValue(AnimatedProperty, value);
    }

    private static void OnChartChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var view = (CostChartView)sender;
        if (e.OldValue is CostChartViewModel old)
        {
            old.PropertyChanged -= view.OnChanged;
            foreach (var series in old.Series)
                series.PropertyChanged -= view.OnChanged;
        }
        if (e.NewValue is CostChartViewModel chart)
        {
            chart.PropertyChanged += view.OnChanged;
            foreach (var series in chart.Series)
                series.PropertyChanged += view.OnChanged;
        }
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e) => InvalidateVisual();

    private (Rect Faults, Rect Cost) Areas()
    {
        var width = Math.Max(10, ActualWidth - Left - Right);
        var height = Math.Max(20, ActualHeight - 2 * TitleHeight - Gap - 14);
        var faults = new Rect(Left, TitleHeight, width, height * FaultsShare);
        var cost = new Rect(Left, faults.Bottom + Gap + TitleHeight, width, height * (1 - FaultsShare));
        return (faults, cost);
    }

    protected override void OnRender(DrawingContext context)
    {
        var background = TryFindResource("ThemeSurfaceBrush") as Brush ?? Brushes.Transparent;
        context.DrawRectangle(background, null, new Rect(0, 0, ActualWidth, ActualHeight));
        if (Chart is not { } chart)
            return;

        var text = TryFindResource("ThemeSecondaryTextBrush") as Brush ?? Brushes.Gray;
        var accent = TryFindResource("Accent") as Brush ?? Brushes.DodgerBlue;
        var grid = new Pen(TryFindResource("ThemeItemHoverBrush") as Brush ?? Brushes.LightGray, 1);
        var (faults, cost) = Areas();

        Label(context, CostTexts.FaultsTitle, new Point(Left, 0), text);
        Label(context, CostTexts.CostTitle, new Point(Left, faults.Bottom + Gap), text);
        foreach (var area in new[] { faults, cost })
            context.DrawRectangle(null, grid, area);
        Label(context, chart.MaximumFaults.ToString(CultureInfo.CurrentCulture), new Point(4, faults.Top - 2), text);
        Label(context, "0", new Point(4, faults.Bottom - 12), text);
        Label(context, "1", new Point(4, cost.Top - 2), text);
        Label(context, "0", new Point(4, cost.Bottom - 12), text);

        foreach (var phase in chart.Phases)
        {
            var x = faults.Left + phase.X * faults.Width;
            var pen = phase.IsMeasureChange
                ? new Pen(accent, 1)
                : new Pen(text, 0.8) { DashStyle = DashStyles.Dash };
            context.DrawLine(pen, new Point(x, faults.Top), new Point(x, cost.Bottom));
            Label(context, phase.Label, new Point(x + 3, cost.Bottom + 1), text);
        }

        // Pistes cochées, la piste animée en dernier (au-dessus des autres).
        foreach (var series in chart.Series.Where(series => series.IsChecked).OrderBy(series => series.IsAnimated))
        {
            var brush = ReplayPalette.For(series.ColorIndex);
            var pen = new Pen(brush, series.IsAnimated ? 3 : 1.4) { LineJoin = PenLineJoin.Round };
            Draw(context, pen, series.FaultPoints(chart.CurrentX), faults);
            var points = series.CostPoints(chart.CurrentX);
            Draw(context, pen, points, cost);
            if (series.IsRetained && points.Count > 0 && chart.CurrentX >= series.LastX - 1e-9)
                Label(context, "★", Map(points[^1], cost) + new Vector(2, -9), brush, 13);
        }

        var current = faults.Left + chart.CurrentX * faults.Width;
        context.DrawLine(new Pen(accent, 1.5), new Point(current, faults.Top), new Point(current, cost.Bottom));
    }

    private static void Draw(DrawingContext context, Pen pen, IReadOnlyList<ChartPoint> points, Rect area)
    {
        if (points.Count == 0)
            return;
        var geometry = new StreamGeometry();
        using (var figure = geometry.Open())
        {
            figure.BeginFigure(Map(points[0], area), false, false);
            figure.PolyLineTo(points.Skip(1).Select(point => Map(point, area)).ToList(), true, true);
        }
        geometry.Freeze();
        context.DrawGeometry(null, pen, geometry);
    }

    private static Point Map(ChartPoint point, Rect area) =>
        new(area.Left + point.X * area.Width, area.Bottom - point.Y * area.Height);

    private void Label(DrawingContext context, string value, Point at, Brush brush, double size = 10.5)
    {
        var formatted = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        context.DrawText(formatted, at);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Chart is not { } chart || Animated is not { } series)
            return;
        var (faults, _) = Areas();
        var x = (e.GetPosition(this).X - faults.Left) / faults.Width;
        ToolTip = series.FrameNear(x, chart.CurrentX) is { } frame ? $"{series.Name}\n{CostTexts.Detail(frame)}" : null;
    }
}
