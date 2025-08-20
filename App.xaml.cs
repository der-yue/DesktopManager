using System.Windows;
using System.IO;
using System;

namespace DesktopManager
{
    public partial class App : Application
    {
        private System.Threading.Mutex _mutex;
        
        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                base.OnStartup(e);
                
                // 设置应用程序为单实例
                _mutex = new System.Threading.Mutex(true, "DesktopManager", out bool createdNew);
                if (!createdNew)
                {
                    MessageBox.Show("桌面管理器已经在运行中！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    Shutdown();
                    return;
                }
                
                // 设置未处理异常处理
                AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
                {
                    var ex = args.ExceptionObject as Exception;
                    File.AppendAllText("错误日志.txt", $"{DateTime.Now} 未处理异常: {ex?.Message}\n{ex?.StackTrace}\n");
                    MessageBox.Show($"发生未处理异常: {ex?.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                };
            }
            catch (Exception ex)
            {
                File.AppendAllText("错误日志.txt", $"{DateTime.Now} 启动异常: {ex.Message}\n{ex.StackTrace}\n");
                MessageBox.Show($"启动异常: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }
        }
        
        protected override void OnExit(ExitEventArgs e)
        {
            _mutex?.ReleaseMutex();
            base.OnExit(e);
        }
    }
}