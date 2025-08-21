using System;
using System.Runtime.InteropServices;

namespace DesktopManager.Services
{
    /// <summary>
    /// 提供对Windows API的访问
    /// </summary>
    internal static class NativeMethods
    {
        public const int ASFW_ANY = -1;
        
        /// <summary>
        /// 允许指定进程ID的应用程序设置为前台窗口
        /// </summary>
        [DllImport("user32.dll")]
        public static extern bool AllowSetForegroundWindow(int processId);
        
        /// <summary>
        /// 查找窗口
        /// </summary>
        [DllImport("user32.dll")]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        
        /// <summary>
        /// 设置窗口为前台窗口
        /// </summary>
        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);
        
        /// <summary>
        /// 显示窗口
        /// </summary>
        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        
        /// <summary>
        /// 窗口显示状态：正常
        /// </summary>
        public const int SW_NORMAL = 1;
        
        /// <summary>
        /// 窗口显示状态：最小化
        /// </summary>
        public const int SW_MINIMIZE = 2;
        
        /// <summary>
        /// 窗口显示状态：最大化
        /// </summary>
        public const int SW_MAXIMIZE = 3;
        
        /// <summary>
        /// 窗口显示状态：显示
        /// </summary>
        public const int SW_SHOW = 5;
        
        /// <summary>
        /// 窗口显示状态：恢复
        /// </summary>
        public const int SW_RESTORE = 9;
    }
}