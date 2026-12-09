using System.Globalization;
using System.Windows.Data;
using ArchiViewer.Domain.Styling;
using ArchiViewer.UI.Controls.Rendering;

namespace ArchiViewer.UI.Controls.Converters;

/// <summary>Style de trait → pointillés.</summary>
public sealed class DashArrayConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is LineStyle style ? DiagramBrushes.DashArray(style) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
