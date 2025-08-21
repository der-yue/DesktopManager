using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using DesktopManager.Models;

namespace DesktopManager.Services
{
    /// <summary>
    /// 图标管理器
    /// </summary>
    public class IconManager
    {
        private readonly ObservableCollection<IconGroup> _customGroups;
        private readonly Action _saveDataAction;

        public IconManager(ObservableCollection<IconGroup> customGroups, Action saveDataAction)
        {
            _customGroups = customGroups;
            _saveDataAction = saveDataAction;
        }

        /// <summary>
        /// 打开图标
        /// </summary>
        public void OpenIcon(DesktopIcon icon)
        {
            if (icon != null)
            {
                IconService.OpenFile(icon.Path);
            }
        }

        /// <summary>
        /// 删除图标
        /// </summary>
        public void RemoveIcon(DesktopIcon icon)
        {
            if (icon == null) return;

            IconGroup group = FindIconGroup(icon);
            if (group != null)
            {
                if (MessageBox.Show($"确定要删除图标\"{icon.Name}\"吗？", "确认删除",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    group.Icons.Remove(icon);
                    _saveDataAction?.Invoke();
                }
            }
            else
            {
                MessageBox.Show($"无法找到图标\"{icon.Name}\"所属的分组。", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 编辑图标
        /// </summary>
        public void EditIcon(DesktopIcon icon, Window owner)
        {
            if (icon == null) return;

            var panel = new StackPanel { Margin = new Thickness(10) };

            // 名称
            panel.Children.Add(new TextBlock { Text = "名称：", Margin = new Thickness(0, 0, 0, 5) });
            var nameTextBox = new TextBox { Text = icon.Name, Margin = new Thickness(0, 0, 0, 10) };
            panel.Children.Add(nameTextBox);

            // 路径
            panel.Children.Add(new TextBlock { Text = "路径：", Margin = new Thickness(0, 0, 0, 5) });
            var pathTextBox = new TextBox { Text = icon.Path, Margin = new Thickness(0, 0, 0, 10) };
            panel.Children.Add(pathTextBox);

            // 按钮
            var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancelButton = new Button { Content = "取消", Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(5) };
            var saveButton = new Button { Content = "保存", Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(5) };
            buttonPanel.Children.Add(cancelButton);
            buttonPanel.Children.Add(saveButton);
            panel.Children.Add(buttonPanel);

            var dialog = new Window
            {
                Title = "编辑图标",
                SizeToContent = SizeToContent.WidthAndHeight,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = owner,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.ToolWindow
            };

            cancelButton.Click += (s, args) => dialog.DialogResult = false;
            saveButton.Click += (s, args) =>
            {
                icon.Name = nameTextBox.Text;
                icon.Path = pathTextBox.Text;
                _saveDataAction?.Invoke();
                dialog.DialogResult = true;
            };

            dialog.Content = panel;
            dialog.ShowDialog();
        }

        /// <summary>
        /// 查找图标所属的分组
        /// </summary>
        private IconGroup FindIconGroup(DesktopIcon icon)
        {
            foreach (var group in _customGroups)
            {
                if (group.Icons.Contains(icon))
                    return group;
            }
            return null;
        }
    }
}