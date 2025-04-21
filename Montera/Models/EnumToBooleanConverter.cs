using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace Montera.Models
{
    /// <summary>
    /// Конвертер для привязки enum-поля ResetFrequencyType к RadioButton.
    /// </summary>
    public class EnumToBooleanConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value == null || parameter == null)
                return false;

            var enumString = value.ToString();
            var targetString = parameter.ToString();
            return string.Equals(enumString, targetString, StringComparison.InvariantCultureIgnoreCase);
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (parameter == null)
                return AvaloniaProperty.UnsetValue;

            if (value is bool isChecked && isChecked)
            {
                try
                {
                    return Enum.Parse(targetType, parameter.ToString()!, ignoreCase: true);
                }
                catch
                {
                    return AvaloniaProperty.UnsetValue;
                }
            }

            return AvaloniaProperty.UnsetValue;
        }
    }
}