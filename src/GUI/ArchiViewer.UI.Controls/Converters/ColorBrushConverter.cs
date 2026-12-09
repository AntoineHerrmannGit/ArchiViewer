using System.Globalization;
using System.Windows;
using System.Windows.Data;
using ArchiViewer.Domain.Styling;
using ArchiViewer.UI.Controls.Rendering;

namespace ArchiViewer.UI.Controls.Converters;

/// <summary>Couleur de la palette → pinceau uni.</summary>
public sealed class ColorBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        ColorEnum color => DiagramBrushes.Solid(color),
        string hex when !string.IsNullOrEmpty(hex) => DiagramBrushes.Solid(hex),
        _ => DependencyProperty.UnsetValue
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
