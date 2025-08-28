using System;
using System.Windows;
using WinForms = System.Windows.Forms;

namespace DesktopManager.Services
{
    /// <summary>
    /// 系统托盘管理器
    /// </summary>
    public class TrayManager : IDisposable
    {
        private readonly WinForms.NotifyIcon _notifyIcon;
        private readonly Action _restoreAction;
        private readonly Action _exitAction;
        private bool _disposed = false;

        public TrayManager(Action restoreAction, Action exitAction)
        {
            _restoreAction = restoreAction;
            _exitAction = exitAction;

            // 初始化系统托盘图标
            _notifyIcon = new WinForms.NotifyIcon();
            InitializeTrayIcon();
            CreateContextMenu();
        }

        /// <summary>
        /// 初始化托盘图标
        /// </summary>
        private void InitializeTrayIcon()
        {
            try
            {
                // 直接从资源加载图标
                var iconUri = new Uri("pack://application:,,,/Resources/favicon.ico", UriKind.Absolute);
                var iconStream = Application.GetResourceStream(iconUri)?.Stream;
                if (iconStream != null)
                {
                    _notifyIcon.Icon = new System.Drawing.Icon(iconStream);
                }
                else
                {
                    // 回退方法：尝试从程序集路径提取图标
                    var asmPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                    _notifyIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(asmPath);
                }
            }
            catch
            {
                _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
            }

            _notifyIcon.Visible = false;
            _notifyIcon.Text = "桌面管理器";
            _notifyIcon.DoubleClick += (s, e) => _restoreAction?.Invoke();
        }

        /// <summary>
        /// 创建右键菜单
        /// </summary>
        private void CreateContextMenu()
        {
            var menu = new WinForms.ContextMenuStrip();
            
            var openItem = new WinForms.ToolStripMenuItem("打开");
            openItem.Click += (s, e) => _restoreAction?.Invoke();
            
            var exitItem = new WinForms.ToolStripMenuItem("退出");
            exitItem.Click += (s, e) => _exitAction?.Invoke();
            
            menu.Items.Add(openItem);
            menu.Items.Add(exitItem);
            _notifyIcon.ContextMenuStrip = menu;
        }

        /// <summary>
        /// 显示托盘图标
        /// </summary>
        public void ShowTrayIcon()
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = true;
                
                // 只有第一次使用时才显示提示
                if (!DataService.GetHasShownTrayTip())
                {
                    try
                    {
                        _notifyIcon.ShowBalloonTip(1500, "桌面管理器", "程序已最小化到系统托盘，双击图标恢复。", WinForms.ToolTipIcon.Info);
                        // 设置已显示过提示
                        DataService.SetHasShownTrayTip(true);
                    }
                    catch { }
                }
            }
        }

        /// <summary>
        /// 隐藏托盘图标
        /// </summary>
        public void HideTrayIcon()
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
            }
        }

        /// <summary>
        /// 显示气球提示
        /// </summary>
        public void ShowBalloonTip(string title, string text, WinForms.ToolTipIcon icon = WinForms.ToolTipIcon.Info, int timeout = 1500)
        {
            try
            {
                _notifyIcon?.ShowBalloonTip(timeout, title, text, icon);
            }
            catch { }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                try
                {
                    if (_notifyIcon != null)
                    {
                        _notifyIcon.Visible = false;
                        _notifyIcon.Dispose();
                    }
                }
                catch { }
                _disposed = true;
            }
        }
    }
}