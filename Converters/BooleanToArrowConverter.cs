using System;
using System.Globalization;
using System.Windows.Data;

namespace DesktopManager.Converters
{
    public class BooleanToArrowConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                // 展开状态显示向上箭头，折叠状态显示向下箭头
                return boolValue ? "▲" : "▼";
            }
            return "▼";
        }
        
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value?.ToString() == "▲";
        }
    }
}