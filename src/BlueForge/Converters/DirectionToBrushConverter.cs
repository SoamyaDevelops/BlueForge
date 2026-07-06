using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using BlueForge.Models;

namespace BlueForge.Converters;

public sealed class DirectionToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is PacketDirection direction && Application.Current is not null)
        {
            var key = direction == PacketDirection.TX ? "BrushTx" : "BrushRx";
            return Application.Current.Resources[key];
        }
        return Brushes.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
