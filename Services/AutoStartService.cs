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
                // 获取应用程序的完整路径
                string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                
                // 确保路径有效
                if (string.IsNullOrEmpty(exePath) || !System.IO.File.Exists(exePath))
                {
                    // 备用方法
                    exePath = AppDomain.CurrentDomain.BaseDirectory;
                    string executableName = AppDomain.CurrentDomain.FriendlyName;
                    if (!executableName.EndsWith(".exe"))
                        executableName += ".exe";
                    
                    exePath = System.IO.Path.Combine(exePath, executableName);
                }
                
                // 添加引号以处理路径中的空格
                string registryValue = $"\"{exePath}\"";
                
                // 尝试使用两种方法写入注册表
                bool success = false;
                
                // 方法1: 使用CurrentUser
                try
                {
                    using var key = Registry.CurrentUser.CreateSubKey(RegistryKey);
                    key?.SetValue(AppName, registryValue);
                    
                    // 验证设置是否成功
                    var setValue = key?.GetValue(AppName);
                    if (setValue != null && setValue.ToString().Equals(registryValue))
                    {
                        success = true;
                    }
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"方法1失败: {ex.Message}", "调试信息", 
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                }
                
                // 方法2: 如果方法1失败，尝试使用LocalMachine (需要管理员权限)
                if (!success)
                {
                    try
                    {
                        using var key = Registry.LocalMachine.CreateSubKey(RegistryKey);
                        key?.SetValue(AppName, registryValue);
                        
                        // 验证设置是否成功
                        var setValue = key?.GetValue(AppName);
                        if (setValue != null && setValue.ToString().Equals(registryValue))
                        {
                            success = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Windows.MessageBox.Show($"方法2失败: {ex.Message}\n可能需要以管理员身份运行应用", "调试信息", 
                            System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                    }
                }
                
                // 显示路径信息以便调试
                if (!success)
                {
                    string message = $"无法设置开机自启动\n" +
                                    $"应用路径: {exePath}\n" +
                                    $"注册表值: {registryValue}\n" +
                                    $"请尝试以管理员身份运行应用";
                    
                    System.Windows.MessageBox.Show(message, "设置失败", 
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                }
                else
                {
                    System.Windows.MessageBox.Show("已成功设置开机自启动", "设置成功", 
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                }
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