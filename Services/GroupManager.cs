using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using DesktopManager.Models;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;

namespace DesktopManager.Services
{
    /// <summary>
    /// 分组管理器
    /// </summary>
    public class GroupManager
    {
        private readonly ObservableCollection<IconGroup> _customGroups;
        private readonly Action _saveDataAction;

        public GroupManager(ObservableCollection<IconGroup> customGroups, Action saveDataAction)
        {
            _customGroups = customGroups;
            _saveDataAction = saveDataAction;
        }

        /// <summary>
        /// 添加新分组
        /// </summary>
        public void AddCustomGroup()
        {
            var dialog = new InputDialog("新建分组", "请输入分组名称：");
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.InputText))
            {
                var newGroup = new IconGroup(dialog.InputText);
                _customGroups.Add(newGroup);
                _saveDataAction?.Invoke();
            }
        }

        /// <summary>
        /// 添加新分组（内联方式）
        /// </summary>
        public string AddNewGroup(string groupName)
        {
            if (string.IsNullOrWhiteSpace(groupName))
            {
                return "请输入分组名称";
            }

            if (_customGroups.Any(g => g.Name == groupName))
            {
                return "分组名称已存在";
            }

            var newGroup = new IconGroup(groupName);
            _customGroups.Add(newGroup);
            _saveDataAction?.Invoke();

            return null; // 成功
        }

        /// <summary>
        /// 编辑分组名称
        /// </summary>
        public void EditGroup(IconGroup group)
        {
            if (group == null) return;

            var dialog = new InputDialog("编辑分组", "请输入新的分组名称：", group.Name);
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.InputText))
            {
                group.Name = dialog.InputText;
                _saveDataAction?.Invoke();
            }
        }

        /// <summary>
        /// 删除分组
        /// </summary>
        public void RemoveGroup(IconGroup group)
        {
            if (group == null) return;

            if (MessageBox.Show($"确定要删除分组\"{group.Name}\"吗？", "确认删除",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _customGroups.Remove(group);
                _saveDataAction?.Invoke();
            }
        }

        /// <summary>
        /// 删除分组（通过名称）
        /// </summary>
        public void RemoveGroup(string groupName)
        {
            if (string.IsNullOrEmpty(groupName)) return;

            if (MessageBox.Show($"确定要删除分组\"{groupName}\"吗？", "确认删除",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                for (int i = _customGroups.Count - 1; i >= 0; i--)
                {
                    if (_customGroups[i].Name == groupName)
                    {
                        _customGroups.RemoveAt(i);
                        _saveDataAction?.Invoke();
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// 向分组添加图标
        /// </summary>
        public void AddIconToGroup(IconGroup group, Button button)
        {
            if (group == null) return;

            var contextMenu = new ContextMenu();

            // 添加文件选项
            var fileMenuItem = new MenuItem { Header = "选择文件" };
            fileMenuItem.Click += (s, args) =>
            {
                var openFileDialog = new OpenFileDialog
                {
                    Filter = "可执行文件|*.exe|快捷方式|*.lnk|所有文件|*.*",
                    Multiselect = true
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    int addedCount = 0;
                    int skippedCount = 0;
                    
                    foreach (var fileName in openFileDialog.FileNames)
                    {
                        if (group.Icons.Any(i => string.Equals(i.Path, fileName, StringComparison.OrdinalIgnoreCase)))
                        {
                            skippedCount++;
                            continue;
                        }
                        
                        var icon = new DesktopIcon
                        {
                            Name = Path.GetFileNameWithoutExtension(fileName),
                            Path = fileName,
                            IconPath = fileName,
                            Icon = IconService.GetFileIcon(fileName)
                        };

                        group.Icons.Add(icon);
                        addedCount++;
                    }

                    if (addedCount > 0)
                    {
                        _saveDataAction?.Invoke();
                    }
                    
                    if (skippedCount > 0)
                    {
                        MessageBox.Show($"已添加 {addedCount} 个图标，跳过 {skippedCount} 个重复图标。", 
                            "添加结果", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            };
            contextMenu.Items.Add(fileMenuItem);

            // 添加文件夹选项
            var folderMenuItem = new MenuItem { Header = "选择文件夹" };
            folderMenuItem.Click += (s, args) =>
            {
                var folderDialog = new WinForms.FolderBrowserDialog
                {
                    Description = "选择要添加的文件夹",
                    UseDescriptionForTitle = true,
                    ShowNewFolderButton = true
                };

                if (folderDialog.ShowDialog() == WinForms.DialogResult.OK)
                {
                    var folderPath = folderDialog.SelectedPath;
                    
                    if (group.Icons.Any(i => string.Equals(i.Path, folderPath, StringComparison.OrdinalIgnoreCase)))
                    {
                        MessageBox.Show("该文件夹已存在于此分组中。", "重复添加", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    
                    var icon = new DesktopIcon
                    {
                        Name = Path.GetFileName(folderPath),
                        Path = folderPath,
                        IconPath = folderPath,
                        Icon = IconService.GetFolderIcon()
                    };

                    group.Icons.Add(icon);
                    _saveDataAction?.Invoke();
                }
            };
            contextMenu.Items.Add(folderMenuItem);

            contextMenu.PlacementTarget = button;
            contextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            contextMenu.IsOpen = true;
        }
    }
}