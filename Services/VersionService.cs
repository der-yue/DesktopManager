using System;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Windows;

namespace DesktopManager.Services
{
    public static class VersionService
    {
        private const string MutexName = "DesktopManagerInstanceMutex";
        private static Mutex _mutex;
        private static bool _versionChecked = false;
        private static string _cachedVersionString;
        private static Version _cachedVersion;
        
        /// <summary>
        /// 获取当前应用程序的版本号
        /// </summary>
        public static Version GetCurrentVersion()
        {
            if (_cachedVersion == null)
            {
                _cachedVersion = Assembly.GetExecutingAssembly().GetName().Version;
            }
            return _cachedVersion;
        }
        
        /// <summary>
        /// 获取格式化的版本号字符串
        /// </summary>
        public static string GetVersionString()
        {
            if (_cachedVersionString == null)
            {
                var version = GetCurrentVersion();
                _cachedVersionString = $"v{version.Major}.{version.Minor}.{version.Build}.{version.Revision} - by Tie with CodeBuddy";
            }
            return _cachedVersionString;
        }
        
        /// <summary>
        /// 检查是否有其他实例正在运行，并进行版本比较
        /// </summary>
        /// <returns>如果当前实例应该继续运行，则返回true；否则返回false</returns>
        public static bool CheckAndHandleVersion()
        {
            // 使用静态变量确保只检查一次
            if (_versionChecked)
            {
                return true;
            }
            
            // 立即标记为已检查，防止重复调用
            _versionChecked = true;
            bool createdNew;
            
            try
            {
                // 使用全局Mutex检查是否有其他实例在运行
                string mutexId = $"Global\\{MutexName}_{{E1A79644-F2BA-4F5D-A2D7-BB0C7C1BE434}}";
                _mutex = new Mutex(true, mutexId, out createdNew);
                
                if (!createdNew)
                {
                    Debug.WriteLine("检测到已有实例在运行");
                    
                    // 显示提示窗口
                    string versionInfo = GetVersionString();
                    
                    // 在UI线程上显示消息框
                    if (Application.Current != null)
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            MessageBox.Show($"已有一个桌面管理器实例正在运行\n当前版本: {versionInfo}", 
                                "桌面管理器", MessageBoxButton.OK, MessageBoxImage.Information);
                        });
                    }
                    
                    // 释放资源并退出当前实例
                    ReleaseResources();
                    return false;
                }
                
                // 注册应用程序退出事件，确保释放资源
                if (Application.Current != null)
                {
                    Application.Current.Exit += (s, e) => ReleaseResources();
                }
                
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"版本检查错误: {ex.Message}");
                return true; // 出错时继续运行
            }
        }
        
        /// <summary>
        /// 释放资源
        /// </summary>
        private static void ReleaseResources()
        {
            try
            {
                // 释放互斥锁
                if (_mutex != null)
                {
                    try
                    {
                        _mutex.ReleaseMutex();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"释放互斥锁失败: {ex.Message}");
                    }
                    finally
                    {
                        _mutex.Dispose();
                        _mutex = null;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"清理资源错误: {ex.Message}");
            }
        }
    }
}
