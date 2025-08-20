#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using DesktopManager.Models;

namespace DesktopManager.Services
{
    public class IconService
    {
[DllImport("shell32.dll", CharSet = CharSet.Auto)]
private static extern IntPtr ExtractIcon(IntPtr hInst, [MarshalAs(UnmanagedType.LPWStr)] string lpszExeFileName, int nIconIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);
        
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, out SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        private const uint SHGFI_ICON = 0x000000100;
        private const uint SHGFI_LARGEICON = 0x000000000;
        private const uint SHGFI_SMALLICON = 0x000000001;
        private const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;
        private const uint FILE_ATTRIBUTE_DIRECTORY = 0x00000010;

        public static List<DesktopIcon> GetDesktopIcons()
        {
            var icons = new List<DesktopIcon>();
            var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            
            try
            {
                var files = Directory.GetFiles(desktopPath);
                var directories = Directory.GetDirectories(desktopPath);
                
                // 处理文件
                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    var icon = new DesktopIcon
                    {
                        Name = Path.GetFileNameWithoutExtension(file),
                        Path = file,
                        Group = GetFileGroup(fileInfo.Extension),
                        IconPath = file,
                        LastModified = fileInfo.LastWriteTime,
                        // 获取文件图标
                        Icon = GetFileIcon(file)
                    };
                    icons.Add(icon);
                }
                
                // 处理文件夹
                foreach (var dir in directories)
                {
                    var dirInfo = new DirectoryInfo(dir);
                    var icon = new DesktopIcon
                    {
                        Name = dirInfo.Name,
                        Path = dir,
                        Group = "文件夹",
                        IconPath = dir,
                        LastModified = dirInfo.LastWriteTime,
                        // 获取文件夹图标
                        Icon = GetFolderIcon()
                    };
                    icons.Add(icon);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"获取桌面图标时出错: {ex.Message}", "错误", 
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
            
            return icons;
        }
        
        private static string GetFileGroup(string extension)
        {
            return extension.ToLower() switch
            {
                ".exe" => "应用程序",
                ".lnk" => "快捷方式",
                ".txt" or ".doc" or ".docx" or ".pdf" or ".xls" or ".xlsx" or ".ppt" or ".pptx" => "文档",
                ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".tif" or ".tiff" or ".webp" => "图片",
                ".mp3" or ".wav" or ".flac" or ".aac" or ".ogg" or ".wma" => "音频",
                ".mp4" or ".avi" or ".mkv" or ".mov" or ".wmv" or ".flv" or ".webm" => "视频",
                ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "压缩包",
                ".html" or ".htm" or ".css" or ".js" or ".php" or ".py" or ".java" or ".cs" => "代码文件",
                _ => "其他文件"
            };
        }
        
        public static Icon? GetFileIcon(string filePath)
        {
            try
            {
                if (string.IsNullOrEmpty(filePath))
                    return null;

                SHFILEINFO shfi;
                uint flags = SHGFI_ICON | SHGFI_LARGEICON;
                uint attribs = 0;

                // 如果文件不存在（例如快捷方式目标不可用），使用 USEFILEATTRIBUTES 仍可获取类型图标
                if (!File.Exists(filePath))
                {
                    flags |= SHGFI_USEFILEATTRIBUTES;
                }

                IntPtr res = SHGetFileInfo(filePath, attribs, out shfi, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), flags);
                if (shfi.hIcon != IntPtr.Zero)
                {
                    var icon = (Icon)Icon.FromHandle(shfi.hIcon).Clone();
                    DestroyIcon(shfi.hIcon);
                    return icon;
                }

                if (File.Exists(filePath))
                {
                    var icon = Icon.ExtractAssociatedIcon(filePath);
                    return icon;
                }
            }
            catch (Exception)
            {
                // 忽略图标提取错误
            }

            return null;
        }
        
        public static Icon? GetFolderIcon()
        {
            try
            {
                // 首先尝试通过 SHGetFileInfo 获取文件夹图标
                SHFILEINFO shfi;
                var flags = SHGFI_ICON | SHGFI_LARGEICON;
                IntPtr res = SHGetFileInfo(Environment.GetFolderPath(Environment.SpecialFolder.Windows), FILE_ATTRIBUTE_DIRECTORY, out shfi, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), flags);
                if (shfi.hIcon != IntPtr.Zero)
                {
                    var icon = (Icon)Icon.FromHandle(shfi.hIcon).Clone();
                    DestroyIcon(shfi.hIcon);
                    return icon;
                }

                // 回退到从 shell32.dll 提取固定索引图标
                var shell32 = Path.Combine(Environment.SystemDirectory, "shell32.dll");
                var handle = ExtractIcon(IntPtr.Zero, shell32, 3); // 文件夹图标索引
                if (handle != IntPtr.Zero)
                {
                    var icon = (Icon)Icon.FromHandle(handle).Clone();
                    DestroyIcon(handle);
                    return icon;
                }
            }
            catch (Exception)
            {
                // 忽略图标提取错误
            }

            return null;
        }
        
        /// <summary>
        /// 检查路径是否为文件夹
        /// </summary>
        public static bool IsFolder(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;
                
            return Directory.Exists(path);
        }
        
        public static void OpenFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath) || Directory.Exists(filePath))
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = filePath,
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"无法打开文件: {ex.Message}", "错误", 
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
        
        public static void SetWindowTransparent(IntPtr hwnd, bool enable)
        {
            try
            {
                // 设置窗口扩展样式
                const int GWL_EXSTYLE = -20;
                const int WS_EX_TRANSPARENT = 0x00000020;
                const int WS_EX_LAYERED = 0x00080000;
                
                int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
                
                if (enable)
                {
                    exStyle |= WS_EX_TRANSPARENT | WS_EX_LAYERED;
                }
                else
                {
                    exStyle &= ~WS_EX_TRANSPARENT;
                }

                _ = SetWindowLong(hwnd, GWL_EXSTYLE, exStyle);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"设置窗口透明时出错: {ex.Message}", "错误", 
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
        
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);
        
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
    }
}