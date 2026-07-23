using System;
using System.Globalization;
using System.Windows.Data;

namespace FreezeCoconut.Views;

/// <summary>
/// Converte um enum ↔ seu índice inteiro (para ComboBox.SelectedIndex).
/// </summary>
public sealed class EnumIndexConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value == null ? 0 : System.Convert.ToInt32(value);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        int index = value == null ? 0 : System.Convert.ToInt32(value);
        return Enum.ToObject(targetType, index);
    }
}
