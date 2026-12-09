using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using ArchiViewer.Domain.Styling;
using ArchiViewer.UI.Controls.Rendering;

namespace ArchiViewer.UI.Controls.Converters;

/// <summary>[Couleur, Remplissage] → pinceau de remplissage.</summary>
public sealed class FillBrushConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [ColorEnum color, FillingStyle filling] ? DiagramBrushes.Fill(color, filling) : Brushes.Transparent;

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
