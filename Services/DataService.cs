using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using DesktopManager.Models;

namespace DesktopManager.Services
{
    public class DataService
    {
        private static readonly string DataFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DesktopManager",
            "data.json");
        
        public static void SaveData(List<IconGroup> groups, List<IconGroup> customGroups, bool isSidebarVisible = false, System.Windows.HorizontalAlignment sidebarAlignment = System.Windows.HorizontalAlignment.Left)
        {
            try
            {
                var directory = Path.GetDirectoryName(DataFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory!);
                }
                
                var data = new
                {
                    IsSidebarVisible = isSidebarVisible,
                    SidebarAlignment = (int)sidebarAlignment,
                    HasShownTrayTip = GetHasShownTrayTip(),
                    Groups = groups.Select(g => new
                    {
                        g.Name,
                        g.IsExpanded,
                        g.IsVisible,
                        IsCustom = false,
                        Icons = g.Icons.Select(i => new
                        {
                            i.Name,
                            i.Path,
                            i.Group,
                            i.IsVisible,
                            i.LastModified
                        }).ToList()
                    }).ToList(),
                    CustomGroups = customGroups.Select(g => new
                    {
                        g.Name,
                        g.IsExpanded,
                        g.IsVisible,
                        IsCustom = true,
                        Icons = g.Icons.Select(i => new
                        {
                            i.Name,
                            i.Path,
                            i.Group,
                            i.IsVisible,
                            i.LastModified
                        }).ToList()
                    }).ToList()
                };
                
                var json = JsonConvert.SerializeObject(data, Formatting.Indented);
                File.WriteAllText(DataFilePath, json);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"保存数据时出错: {ex.Message}", "错误", 
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
        
        public static List<IconGroup> LoadData(out bool isSidebarVisible, out System.Windows.HorizontalAlignment sidebarAlignment, out List<IconGroup> customGroups)
        {
            isSidebarVisible = false;
            sidebarAlignment = System.Windows.HorizontalAlignment.Left;
            customGroups = new List<IconGroup>();
            
            try
            {
                if (!File.Exists(DataFilePath))
                {
                    customGroups = CreateDefaultCustomGroups();
                    return CreateDefaultGroups();
                }
                
                var json = File.ReadAllText(DataFilePath);
                var data = JsonConvert.DeserializeObject<dynamic>(json);
                
                // 加载侧边栏状态和其他配置
                try
                {
                    if (data.IsSidebarVisible != null)
                    {
                        isSidebarVisible = (bool)data.IsSidebarVisible;
                    }
                    
                    if (data.SidebarAlignment != null)
                    {
                        int alignmentValue = (int)data.SidebarAlignment;
                        sidebarAlignment = (System.Windows.HorizontalAlignment)alignmentValue;
                    }
                    
                    // 读取是否已显示过托盘提示
                    if (data.HasShownTrayTip == null)
                    {
                        // 如果数据文件存在但没有这个字段，说明是旧版本升级，
                        // 假设用户已经看过提示了
                        SetHasShownTrayTip(true);
                    }
                }
                catch
                {
                    // 忽略转换错误，使用默认值
                }
                
                var groups = new List<IconGroup>();
                
                // 加载普通分组
                if (data.Groups != null)
                {
                    foreach (var groupData in data.Groups)
                    {
                        var group = new IconGroup(groupData.Name.ToString())
                        {
                            IsExpanded = groupData.IsExpanded,
                            IsVisible = groupData.IsVisible
                        };
                        
                        if (groupData.Icons != null)
                        {
                            foreach (var iconData in groupData.Icons)
                            {
                                var icon = new DesktopIcon
                                {
                                    Name = iconData.Name.ToString(),
                                    Path = iconData.Path.ToString(),
                                    Group = iconData.Group.ToString(),
                                    IsVisible = iconData.IsVisible,
                                    LastModified = iconData.LastModified
                                };
                                
                                // 重新加载图标
                                if (File.Exists(icon.Path))
                                {
                                    icon.Icon = IconService.GetFileIcon(icon.Path);
                                }
                                else if (Directory.Exists(icon.Path))
                                {
                                    icon.Icon = IconService.GetFolderIcon();
                                }
                                
                                group.Icons.Add(icon);
                            }
                        }
                        
                        groups.Add(group);
                    }
                }
                
                // 加载自定义分组
                if (data.CustomGroups != null)
                {
                    foreach (var groupData in data.CustomGroups)
                    {
                        var group = new IconGroup(groupData.Name.ToString())
                        {
                            IsExpanded = groupData.IsExpanded,
                            IsVisible = groupData.IsVisible
                        };
                        
                        if (groupData.Icons != null)
                        {
                            foreach (var iconData in groupData.Icons)
                            {
                                var icon = new DesktopIcon
                                {
                                    Name = iconData.Name.ToString(),
                                    Path = iconData.Path.ToString(),
                                    Group = iconData.Group.ToString(),
                                    IsVisible = iconData.IsVisible,
                                    LastModified = iconData.LastModified
                                };
                                
                                // 重新加载图标
                                if (File.Exists(icon.Path))
                                {
                                    icon.Icon = IconService.GetFileIcon(icon.Path);
                                }
                                else if (Directory.Exists(icon.Path))
                                {
                                    icon.Icon = IconService.GetFolderIcon();
                                }
                                
                                group.Icons.Add(icon);
                            }
                        }
                        
                        customGroups.Add(group);
                    }
                }
                
                if (groups.Count == 0)
                {
                    groups = CreateDefaultGroups();
                }
                
                if (customGroups.Count == 0)
                {
                    customGroups = CreateDefaultCustomGroups();
                }
                
                return groups;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"加载数据时出错: {ex.Message}", "错误", 
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                customGroups = CreateDefaultCustomGroups();
                return CreateDefaultGroups();
            }
        }
        
        private static List<IconGroup> CreateDefaultGroups()
        {
            return new List<IconGroup>
            {
                new IconGroup("应用程序"),
                new IconGroup("快捷方式"),
                new IconGroup("文档"),
                new IconGroup("图片"),
                new IconGroup("视频"),
                new IconGroup("音频"),
                new IconGroup("压缩包"),
                new IconGroup("文件夹"),
                new IconGroup("代码文件"),
                new IconGroup("其他文件")
            };
        }
        
        private static List<IconGroup> CreateDefaultCustomGroups()
        {
            return new List<IconGroup>
            {
                new IconGroup("常用应用"),
                new IconGroup("工作工具"),
                new IconGroup("娱乐应用")
            };
        }
        
        // 获取是否已显示过托盘提示
        public static bool GetHasShownTrayTip()
        {
            try
            {
                if (!File.Exists(DataFilePath))
                {
                    return false;
                }
                
                var json = File.ReadAllText(DataFilePath);
                var data = JsonConvert.DeserializeObject<dynamic>(json);
                
                if (data.HasShownTrayTip != null)
                {
                    return (bool)data.HasShownTrayTip;
                }
                
                return false;
            }
            catch
            {
                return false;
            }
        }
        
        // 设置已显示过托盘提示
        public static void SetHasShownTrayTip(bool value)
        {
            try
            {
                if (!File.Exists(DataFilePath))
                {
                    return;
                }
                
                var json = File.ReadAllText(DataFilePath);
                var data = JsonConvert.DeserializeObject<dynamic>(json);
                
                // 创建一个新的对象，保留原有属性
                var updatedData = new
                {
                    IsSidebarVisible = data.IsSidebarVisible,
                    SidebarAlignment = data.SidebarAlignment,
                    HasShownTrayTip = value,
                    Groups = data.Groups,
                    CustomGroups = data.CustomGroups
                };
                
                var updatedJson = JsonConvert.SerializeObject(updatedData, Formatting.Indented);
                File.WriteAllText(DataFilePath, updatedJson);
            }
            catch
            {
                // 忽略错误
            }
        }
        
        public static void BackupData()
        {
            try
            {
                if (File.Exists(DataFilePath))
                {
                    var backupDir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "DesktopManager",
                        "Backups");
                    
                    if (!Directory.Exists(backupDir))
                    {
                        Directory.CreateDirectory(backupDir);
                    }
                    
                    var backupFile = Path.Combine(
                        backupDir,
                        $"data_backup_{DateTime.Now:yyyyMMdd_HHmmss}.json");
                    
                    File.Copy(DataFilePath, backupFile);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"备份数据时出错: {ex.Message}", "错误", 
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }
}