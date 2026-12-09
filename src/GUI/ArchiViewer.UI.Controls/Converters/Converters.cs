using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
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

/// <summary>[Couleur, Remplissage] → pinceau de remplissage.</summary>
public sealed class FillBrushConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [ColorEnum color, FillingStyle filling] ? DiagramBrushes.Fill(color, filling) : Brushes.Transparent;

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>[Couleur, Style de trait] → pinceau du trait (transparent pour le style « Transparent »).</summary>
public sealed class LineBrushConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [ColorEnum color, LineStyle style] ? DiagramBrushes.Line(color, style) : Brushes.Transparent;

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Style de trait → pointillés.</summary>
public sealed class DashArrayConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is LineStyle style ? DiagramBrushes.DashArray(style) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Booléen → visibilité ; le paramètre « Inverse » inverse le résultat.</summary>
public sealed class VisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var visible = value switch
        {
            bool flag => flag,
            string text => !string.IsNullOrEmpty(text),
            null => false,
            _ => true
        };
        if (string.Equals(parameter as string, "Inverse", StringComparison.Ordinal))
            visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Booléen inversé (pour IsEnabled, etc.).</summary>
public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}

/// <summary>Nom de police → FontFamily.</summary>
public sealed class FontFamilyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string name && !string.IsNullOrWhiteSpace(name) ? new FontFamily(name) : DependencyProperty.UnsetValue;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
