using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ArchiViewer.UI.Views.Replay;

/// <summary>Rang de couleur d’une piste → pinceau de <see cref="ReplayPalette"/>.</summary>
public sealed class ReplayColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is int index ? ReplayPalette.For(index) : Brushes.Transparent;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
