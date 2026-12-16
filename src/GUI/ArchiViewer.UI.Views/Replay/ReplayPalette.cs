using System.Windows.Media;

namespace ArchiViewer.UI.Views.Replay;

/// <summary>Couleurs des pistes de la relecture, lisibles sur les thèmes clair et sombre (graphique et légende).</summary>
public static class ReplayPalette
{
    private static readonly Brush[] Brushes = new[]
        {
            "#4E79A7", "#F28E2B", "#E15759", "#76B7B2", "#59A14F", "#EDC948", "#B07AA1", "#FF9DA7", "#9C755F", "#8CD17D",
        }
        .Select(code =>
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(code));
            brush.Freeze();
            return (Brush)brush;
        })
        .ToArray();

    /// <summary>Couleur de la piste de rang <paramref name="index"/>.</summary>
    public static Brush For(int index) => Brushes[((index % Brushes.Length) + Brushes.Length) % Brushes.Length];
}
