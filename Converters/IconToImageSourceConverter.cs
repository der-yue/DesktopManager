using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using DesktopManager.Services;
using System.Drawing;

namespace DesktopManager.Converters
{
    public class IconToImageSourceConverter : IValueConverter
    {
        private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "icon_converter.log");

        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                Icon? icon = null;
                string? path = null;

                if (value is Icon vIcon)
                {
                    icon = vIcon;
                }
                else if (value is string s)
                {
                    path = s;
                    if (!string.IsNullOrEmpty(s))
                    {
                        // 先尝试使用 IconService（支持 .lnk/.exe 等）
                        try
                        {
                            icon = IconService.GetFileIcon(s);
                        }
                        catch (Exception ex)
                        {
                            File.AppendAllText(LogPath, $"{DateTime.Now:o} IconService.GetFileIcon threw: {ex}\n");
                        }

                        // 回退到系统关联图标
                        if (icon == null && File.Exists(s))
                        {
                            try
                            {
                                icon = Icon.ExtractAssociatedIcon(s);
                            }
                            catch (Exception ex)
                            {
                                File.AppendAllText(LogPath, $"{DateTime.Now:o} Icon.ExtractAssociatedIcon threw for '{s}': {ex}\n");
                            }
                        }
                    }
                }

                if (icon == null)
                {
                    return DependencyProperty.UnsetValue;
                }

                try
                {
                    var handle = icon.Handle;
                    var bitmapSource = Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(32, 32));
                    bitmapSource.Freeze();
                    return bitmapSource;
                }
                finally
                {
                    try
                    {
                        // Dispose the icon instance if we created/obtained it here
                        icon.Dispose();
                    }
                    catch (Exception ex)
                    {
                        File.AppendAllText(LogPath, $"{DateTime.Now:o} icon.Dispose threw: {ex}\n");
                    }
                }
            }
            catch (Exception ex)
            {
                try
                {
                    File.AppendAllText(LogPath, $"{DateTime.Now:o} Converter top-level exception for value='{value}': {ex}\n");
                }
                catch { }
                return DependencyProperty.UnsetValue;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}