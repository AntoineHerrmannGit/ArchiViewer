using System.Globalization;
using System.Windows;
using System.Windows.Data;
using ArchiViewer.UI.Controls.Rendering;

namespace ArchiViewer.UI.Controls.Converters;

/// <summary>Tracé d’icône (texte) → géométrie.</summary>
public sealed class IconGeometryConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string data && !string.IsNullOrWhiteSpace(data) ? IconGeometry.Parse(data) : DependencyProperty.UnsetValue;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
