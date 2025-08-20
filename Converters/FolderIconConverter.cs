using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace DesktopManager.Converters
{
    /// <summary>
    /// 将路径转换为图标的转换器，如果是文件夹则使用自定义文件夹图标
    /// </summary>
    public class FolderIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                string path = value as string;
                if (string.IsNullOrEmpty(path))
                    return DependencyProperty.UnsetValue;

                // 检查是否为文件夹
                if (Directory.Exists(path))
                {
                    // 使用自定义文件夹图标
                    Uri iconUri = new Uri("pack://application:,,,/Resources/file.png");
                    return new BitmapImage(iconUri);
                }
                else
                {
                    // 对于非文件夹，返回未设置值，让其他转换器处理
                    return DependencyProperty.UnsetValue;
                }
            }
            catch (Exception)
            {
                return DependencyProperty.UnsetValue;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}