using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ArchiViewer.Editing.Text;
using ArchiViewer.Geometry.Edges;
using ArchiViewer.Geometry.Primitives;
using ArchiViewer.Presentation.Infrastructure;
using ArchiViewer.Settings;
using ArchiViewer.UI.Controls.Themes;
using ArchiViewer.UI.Views.Rendering;

namespace ArchiViewer.App.Services;

/// <summary>Minuteurs sur le fil de l’interface.</summary>
public sealed class DispatcherTimerFactory : IUiTimerFactory
{
    public IUiTimer Create(TimeSpan interval) => new Timer(interval);

    private sealed class Timer : IUiTimer
    {
        private readonly DispatcherTimer _timer;

        public Timer(TimeSpan interval)
        {
            _timer = new DispatcherTimer { Interval = interval };
            _timer.Tick += (_, e) => Tick?.Invoke(this, e);
        }

        public event EventHandler? Tick;

        public void Restart()
        {
            _timer.Stop();
            _timer.Start();
        }

        public void Stop() => _timer.Stop();
    }
}

/// <summary>Lecture d’une image : le fichier doit pouvoir être décodé.</summary>
public sealed class WpfImageLoader : IImageLoader
{
    public byte[] Load(string path)
    {
        var data = File.ReadAllBytes(path);
        try
        {
            ImageCache.Decode(data);
        }
        catch (Exception exception) when (exception is NotSupportedException or ArgumentException or FormatException or InvalidOperationException)
        {
            throw new InvalidDataException(exception.Message, exception);
        }
        return data;
    }
}

/// <summary>Applique le thème aux ressources de l’application.</summary>
public sealed class WpfThemeService(DiagramAppearance appearance) : IThemeService
{
    public void Apply(AppTheme theme) =>
        ThemeResources.Apply(Application.Current.Resources, theme == AppTheme.Dark, appearance.ShowCanvasGrid);
}

/// <summary>Polices installées, triées sans tenir compte de la casse.</summary>
public sealed class WpfFontCatalog : IFontCatalog
{
    private IReadOnlyList<string>? _fonts;

    public IReadOnlyList<string> FontFamilies => _fonts ??= Fonts.SystemFontFamilies
        .Select(font => font.Source)
        .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
        .ToArray();
}

/// <summary>
/// Hauteur du titre d’un texte, mesurée comme à l’écran : police du diagramme, 14, semi-gras, retour à la ligne.
/// </summary>
/// <summary>
/// Encombrement exact du libellé d’un lien, tel que <c>EdgeElement</c> l’affiche (police du diagramme, taille,
/// marges et largeur maximale de <see cref="EdgeLabelStyle"/>).
/// <para>
/// L’optimiseur l’appelle depuis plusieurs fils d’arrière-plan : on utilise donc <see cref="FormattedText"/>, qui
/// n’est pas lié au fil de l’interface (contrairement à un <see cref="TextBlock"/>), et un cache partagé.
/// En cas d’échec, l’estimation sans interface graphique prend le relais.
/// </para>
/// </summary>
public sealed class WpfEdgeLabelMeasurer(DiagramAppearance appearance) : IEdgeLabelMeasurer
{
    private readonly ConcurrentDictionary<(string Font, string Label), Size2D?> _cache = new();

    public Size2D? Measure(string? label)
    {
        if (!EdgeLabelStyle.IsVisible(label))
            return null;
        return _cache.GetOrAdd((appearance.DiagramFontFamily, label!), key => MeasureExactly(key.Font, key.Label));
    }

    private static Size2D? MeasureExactly(string font, string label)
    {
        try
        {
            var text = new FormattedText(
                label,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily(font), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                EdgeLabelStyle.FontSize,
                Brushes.Black,
                pixelsPerDip: 1.0)
            {
                MaxTextWidth = EdgeLabelStyle.MaximumTextWidth,
                TextAlignment = TextAlignment.Center
            };
            return new Size2D(
                Math.Ceiling(text.WidthIncludingTrailingWhitespace) + 2 * EdgeLabelStyle.HorizontalPadding,
                Math.Ceiling(text.Height) + 2 * EdgeLabelStyle.VerticalPadding);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException)
        {
            return EstimatedEdgeLabelMeasurer.Instance.Measure(label);
        }
    }
}

/// <summary>Mesure des titres et des zones de texte des notes, avec les polices de <c>NodeElement</c> (fil de l’interface).</summary>
public sealed class WpfTextMeasurer(DiagramAppearance appearance) : INodeTextMeasurer
{
    private readonly TextBlock _title = new()
    {
        FontSize = NoteLayout.TitleFontSize,
        FontWeight = FontWeights.SemiBold,
        TextWrapping = TextWrapping.Wrap
    };

    private readonly TextBlock _body = new()
    {
        FontSize = NoteLayout.BodyFontSize,
        TextWrapping = TextWrapping.Wrap
    };

    public double MeasureHeight(string text, double width) => Measure(_title, text, width);

    public double MeasureBodyHeight(string text, double width) => Measure(_body, text, width);

    private double Measure(TextBlock block, string text, double width)
    {
        block.FontFamily = new FontFamily(appearance.DiagramFontFamily);
        block.Text = text;
        block.Width = width;
        block.Measure(new Size(width, double.PositiveInfinity));
        return block.DesiredSize.Height;
    }
}
