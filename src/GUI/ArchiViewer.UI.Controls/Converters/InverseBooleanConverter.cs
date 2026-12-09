using System.Globalization;
using System.Windows.Data;

namespace ArchiViewer.UI.Controls.Converters;

/// <summary>Booléen inversé (pour IsEnabled, etc.).</summary>
public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}
