using System.Globalization;
using System.Windows.Data;

namespace BlueForge.Converters;

/// <summary>Returns true if the bound value is non-null (used to enable/disable controls tied to selection).</summary>
public sealed class NullToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
