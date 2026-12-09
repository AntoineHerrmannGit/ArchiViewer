using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using ArchiViewer.Domain.Styling;
using ArchiViewer.UI.Controls.Rendering;

namespace ArchiViewer.UI.Controls.Converters;

/// <summary>[Couleur, Style de trait] → pinceau du trait (transparent pour le style « Transparent »).</summary>
public sealed class LineBrushConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [ColorEnum color, LineStyle style] ? DiagramBrushes.Line(color, style) : Brushes.Transparent;

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
