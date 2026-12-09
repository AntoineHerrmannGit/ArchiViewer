using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ArchiViewer.UI.Controls.Converters;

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
