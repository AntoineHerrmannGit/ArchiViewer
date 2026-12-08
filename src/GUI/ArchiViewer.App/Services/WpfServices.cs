using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ArchiViewer.Editing.Text;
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
public sealed class WpfTextMeasurer(DiagramAppearance appearance) : INodeTextMeasurer
{
    private readonly TextBlock _text = new()
    {
        FontSize = 14,
        FontWeight = FontWeights.SemiBold,
        TextWrapping = TextWrapping.Wrap
    };

    public double MeasureHeight(string text, double width)
    {
        _text.FontFamily = new FontFamily(appearance.DiagramFontFamily);
        _text.Text = text;
        _text.Width = width;
        _text.Measure(new Size(width, double.PositiveInfinity));
        return _text.DesiredSize.Height;
    }
}
