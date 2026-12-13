using System.Globalization;
using System.Windows.Data;

namespace VibeCode_V2.Controls;

public sealed class NavigationSelectionConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        string.Equals(value as string, parameter as string, StringComparison.Ordinal);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? parameter! : Binding.DoNothing;
}
