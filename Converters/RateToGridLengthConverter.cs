using System;
using System.Globalization;
using System.Windows.Data;

namespace MarkingBridge.Converters
{
    public class RateToGridLengthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            double rate = 0;
            if (value is double d) rate = d;
            else if (value is int i) rate = i;
            else if (value is float f) rate = f;
            return new System.Windows.GridLength(Math.Max(0, Math.Min(100, rate)), System.Windows.GridUnitType.Star);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is System.Windows.GridLength gl && gl.GridUnitType == System.Windows.GridUnitType.Star)
                return gl.Value;
            return 0.0;
        }
    }
}
