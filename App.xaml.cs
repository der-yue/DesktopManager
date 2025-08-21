using System.Windows;
using System.IO;
using System;
using DesktopManager.Services;

namespace DesktopManager
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                base.OnStartup(e);
                
                // 检查版本并处理进程间通信
                if (!VersionService.CheckAndHandleVersion())
                {
                    // 如果返回false，表示应该退出当前实例
                    Shutdown();
                    return;
                }
                
                // 不再需要设置主窗口引用
                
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
            base.OnExit(e);
        }
    }
}