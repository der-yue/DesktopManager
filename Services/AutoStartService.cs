using System;
using Microsoft.Win32;

namespace DesktopManager.Services
{
    public class AutoStartService
    {
        private const string RegistryKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "DesktopManager";
        
        public static bool IsAutoStartEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RegistryKey);
                return key?.GetValue(AppName) != null;
            }
            catch
            {
                return false;
            }
        }
        
        public static void EnableAutoStart()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(RegistryKey);
                var exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                
                // 处理.NET Core/.NET 5+应用中可能返回DLL路径的情况
                if (exePath.EndsWith(".dll"))
                {
                    exePath = exePath.Replace(".dll", ".exe");
                }
                
                key?.SetValue(AppName, exePath);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"设置开机自启失败: {ex.Message}", "错误", 
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
        
        public static void DisableAutoStart()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(RegistryKey);
                key?.DeleteValue(AppName, false);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"取消开机自启失败: {ex.Message}", "错误", 
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }
} 