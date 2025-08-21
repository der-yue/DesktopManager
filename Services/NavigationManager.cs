using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DesktopManager.Models;

namespace DesktopManager.Services
{
    /// <summary>
    /// 导航管理器
    /// </summary>
    public class NavigationManager
    {
        private readonly ObservableCollection<IconGroup> _systemGroups;
        private readonly ObservableCollection<IconGroup> _customGroups;
        private readonly Window _window;

        public NavigationManager(ObservableCollection<IconGroup> systemGroups, 
                                ObservableCollection<IconGroup> customGroups, 
                                Window window)
        {
            _systemGroups = systemGroups;
            _customGroups = customGroups;
            _window = window;
        }

        /// <summary>
        /// 选择并展开指定分组
        /// </summary>
        public void SelectAndExpandGroup(IconGroup group)
        {
            if (group == null) return;

            // 确保分组是展开的
            group.IsExpanded = true;

            // 延迟执行，确保UI已更新
            _window.Dispatcher.BeginInvoke(new Action(() =>
            {
                ScrollToGroup(group);
            }), DispatcherPriority.Loaded);
        }

        /// <summary>
        /// 处理分组项点击事件
        /// </summary>
        public void HandleGroupItemClick(object sender)
        {
            IconGroup group = null;

            if (sender is TextBlock textBlock && textBlock.DataContext is IconGroup textBlockGroup)
            {
                group = textBlockGroup;
            }
            else if (sender is Border border && border.DataContext is IconGroup borderGroup)
            {
                group = borderGroup;
            }

            if (group != null)
            {
                // 确保分组是展开的
                group.IsExpanded = true;

                // 延迟执行，确保UI已更新
                _window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    ScrollToGroup(group);
                }), DispatcherPriority.Loaded);
            }
        }

        /// <summary>
        /// 滚动到指定分组
        /// </summary>
        private void ScrollToGroup(IconGroup group)
        {
            // 查找右侧ScrollViewer中的所有ItemsControl
            if (_window.FindName("RightContentScrollViewer") is ScrollViewer scrollViewer && 
                scrollViewer.Content is StackPanel stackPanel)
            {
                // 遍历StackPanel中的所有ItemsControl
                foreach (var child in stackPanel.Children)
                {
                    if (child is ItemsControl itemsControl)
                    {
                        // 遍历ItemsControl中的所有项
                        foreach (var item in itemsControl.Items)
                        {
                            // 找到匹配的分组
                            if (item == group)
                            {
                                // 获取该项的容器
                                var container = itemsControl.ItemContainerGenerator.ContainerFromItem(item);
                                if (container is FrameworkElement element)
                                {
                                    // 滚动到该元素
                                    element.BringIntoView();
                                    return;
                                }
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 切换分组展开状态
        /// </summary>
        public void ToggleGroupExpansion(IconGroup group)
        {
            if (group != null)
            {
                group.IsExpanded = !group.IsExpanded;
            }
        }
    }
}