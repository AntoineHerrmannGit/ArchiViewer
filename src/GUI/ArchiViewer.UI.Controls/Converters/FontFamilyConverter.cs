using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace ArchiViewer.UI.Controls.Converters;

/// <summary>Nom de police → FontFamily.</summary>
public sealed class FontFamilyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string name && !string.IsNullOrWhiteSpace(name) ? new FontFamily(name) : DependencyProperty.UnsetValue;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
