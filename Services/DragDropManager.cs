using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DesktopManager.Models;
using System.Collections.ObjectModel;

namespace DesktopManager.Services
{
    /// <summary>
    /// 拖拽功能管理器
    /// </summary>
    public class DragDropManager
    {
        private readonly ObservableCollection<IconGroup> _systemGroups;
        private readonly ObservableCollection<IconGroup> _customGroups;
        private readonly Action _saveDataAction;

        // 拖拽相关变量
        private Point _dragStartPoint;
        private bool _isDragging = false;
        private FrameworkElement _dragSource = null;

        // 图标拖拽相关变量
        private Point _iconDragStartPoint;
        private bool _isIconDragging = false;
        private Button _iconDragSource = null;

        // 自动滚动相关
        private DispatcherTimer _autoScrollTimer;
        private ScrollViewer _currentScrollViewer;
        private double _scrollAmount = 0;

        public DragDropManager(ObservableCollection<IconGroup> systemGroups, 
                              ObservableCollection<IconGroup> customGroups, 
                              Action saveDataAction)
        {
            _systemGroups = systemGroups;
            _customGroups = customGroups;
            _saveDataAction = saveDataAction;
        }

        #region 分组拖拽

        public void HandleGroupPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && sender is Border border && border.DataContext is IconGroup group)
            {
                if (_customGroups.Contains(group))
                {
                    _dragStartPoint = e.GetPosition(null);
                    _dragSource = border;
                    
                    border.MouseMove += Border_MouseMove;
                    border.MouseUp += Border_MouseUp;
                }
            }
        }

        private void Border_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && _dragSource != null && !_isDragging)
            {
                Point currentPosition = e.GetPosition(null);
                Vector diff = _dragStartPoint - currentPosition;
                
                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    _isDragging = true;
                    
                    _dragSource.MouseMove -= Border_MouseMove;
                    _dragSource.MouseUp -= Border_MouseUp;
                    
                    try
                    {
                        IconGroup group = _dragSource.DataContext as IconGroup;
                        DataObject data = new DataObject();
                        data.SetData(typeof(IconGroup), group);
                        DragDrop.DoDragDrop(_dragSource, data, DragDropEffects.Move);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"拖放操作出错: {ex.Message}");
                    }
                    finally
                    {
                        _isDragging = false;
                        _dragSource = null;
                    }
                }
            }
        }
        
        private void Border_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_dragSource != null)
            {
                _dragSource.MouseMove -= Border_MouseMove;
                _dragSource.MouseUp -= Border_MouseUp;
                _dragSource = null;
            }
            _isDragging = false;
        }

        public void HandleGroupDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(IconGroup)) || e.Data.GetDataPresent(typeof(DesktopIcon)))
            {
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }

        public void HandleGroupDrop(object sender, DragEventArgs e)
        {
            // 处理分组拖放排序
            if (e.Data.GetDataPresent(typeof(IconGroup)) && sender is Border groupBorder && groupBorder.DataContext is IconGroup groupTargetGroup)
            {
                var sourceGroup = e.Data.GetData(typeof(IconGroup)) as IconGroup;
                if (sourceGroup != null && _customGroups.Contains(sourceGroup) && _customGroups.Contains(groupTargetGroup))
                {
                    if (sourceGroup == groupTargetGroup) return;

                    try
                    {
                        int sourceIndex = _customGroups.IndexOf(sourceGroup);
                        int targetIndex = _customGroups.IndexOf(groupTargetGroup);

                        _customGroups.Remove(sourceGroup);
                        _customGroups.Insert(targetIndex, sourceGroup);

                        _saveDataAction?.Invoke();
                        return;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"分组排序出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
            }

            // 处理图标拖放
            HandleIconDrop(sender, e);
        }

        #endregion

        #region 图标拖拽

        public void HandleIconPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Button button && button.Tag is DesktopIcon icon)
            {
                _iconDragStartPoint = e.GetPosition(null);
                _iconDragSource = button;
                _isIconDragging = false;
            }
        }
        
        public void HandleIconPreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && _iconDragSource != null && !_isIconDragging)
            {
                Point currentPosition = e.GetPosition(null);
                Vector diff = _iconDragStartPoint - currentPosition;
                
                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    _isIconDragging = true;
                    
                    if (_iconDragSource.Tag is DesktopIcon icon)
                    {
                        try
                        {
                            DataObject data = new DataObject();
                            data.SetData(typeof(DesktopIcon), icon);
                            
                            DragDropEffects result = DragDrop.DoDragDrop(_iconDragSource, data, DragDropEffects.Copy | DragDropEffects.Move);
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"拖拽操作失败: {ex.Message}");
                        }
                        finally
                        {
                            _isIconDragging = false;
                            _iconDragSource = null;
                        }
                    }
                }
            }
        }
        
        public void HandleIconPreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            _iconDragSource = null;
            _isIconDragging = false;
        }

        public void HandleIconsPanelDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(DesktopIcon)))
            {
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }

        public void HandleIconsPanelDrop(object sender, DragEventArgs e)
        {
            HandleIconDrop(sender, e);
        }

        private void HandleIconDrop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(DesktopIcon))) return;

            IconGroup iconTargetGroup = null;
            
            if (sender is Border iconBorder && iconBorder.DataContext is IconGroup group1)
            {
                iconTargetGroup = group1;
            }
            else if (sender is ItemsControl itemsControl && itemsControl.Tag is IconGroup group2)
            {
                iconTargetGroup = group2;
            }
            
            if (iconTargetGroup == null) return;

            var icon = e.Data.GetData(typeof(DesktopIcon)) as DesktopIcon;
            if (icon == null) return;

            try
            {
                IconGroup sourceGroup = FindIconGroup(icon);
                if (sourceGroup == null) return;

                bool isSystemIcon = _systemGroups.Contains(sourceGroup);
                bool isTargetSystemGroup = _systemGroups.Contains(iconTargetGroup);
                
                if (isTargetSystemGroup)
                {
                    MessageBox.Show("不能将图标拖入系统分组", "操作限制", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                
                if (sourceGroup == iconTargetGroup)
                {
                    HandleIconReorder(sender, e, icon, iconTargetGroup);
                    return;
                }

                if (iconTargetGroup.Icons.Any(i => string.Equals(i.Path, icon.Path, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show($"图标 \"{icon.Name}\" 已存在于目标分组中", "重复图标", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                if (isSystemIcon)
                {
                    // 复制系统图标
                    var iconCopy = new DesktopIcon
                    {
                        Name = icon.Name,
                        Path = icon.Path,
                        Group = iconTargetGroup.Name,
                        IconPath = icon.IconPath,
                        Icon = icon.Icon,
                        IsVisible = icon.IsVisible,
                        X = icon.X,
                        Y = icon.Y,
                        LastModified = DateTime.Now
                    };
                    
                    iconTargetGroup.Icons.Add(iconCopy);
                }
                else
                {
                    // 移动自定义图标
                    sourceGroup.Icons.Remove(icon);
                    iconTargetGroup.Icons.Add(icon);
                }
                
                _saveDataAction?.Invoke();
                e.Handled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"拖放操作出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void HandleIconReorder(object sender, DragEventArgs e, DesktopIcon icon, IconGroup targetGroup)
        {
            if (!(sender is ItemsControl itemsControl)) return;

            Point dropPosition = e.GetPosition(itemsControl);
            
            DesktopIcon targetIcon = null;
            int targetIndex = -1;
            
            for (int i = 0; i < itemsControl.Items.Count; i++)
            {
                var container = itemsControl.ItemContainerGenerator.ContainerFromIndex(i);
                if (container is FrameworkElement element)
                {
                    var elementBounds = new Rect(element.TranslatePoint(new Point(0, 0), itemsControl), element.RenderSize);
                    
                    if (elementBounds.Contains(dropPosition))
                    {
                        targetIcon = itemsControl.Items[i] as DesktopIcon;
                        targetIndex = i;
                        break;
                    }
                }
            }
            
            if (targetIcon != null && targetIcon != icon)
            {
                int sourceIndex = targetGroup.Icons.IndexOf(icon);
                
                if (sourceIndex != -1 && sourceIndex != targetIndex)
                {
                    targetGroup.Icons.RemoveAt(sourceIndex);
                    
                    if (sourceIndex < targetIndex)
                    {
                        targetIndex--;
                    }
                    
                    targetGroup.Icons.Insert(targetIndex, icon);
                    _saveDataAction?.Invoke();
                }
            }
        }

        private IconGroup FindIconGroup(DesktopIcon icon)
        {
            foreach (var group in _systemGroups)
            {
                if (group.Icons.Contains(icon))
                    return group;
            }
            
            foreach (var group in _customGroups)
            {
                if (group.Icons.Contains(icon))
                    return group;
            }
            
            return null;
        }

        #endregion

        #region 自动滚动

        public void HandleScrollViewerPreviewDragOver(object sender, DragEventArgs e)
        {
            if (sender is ScrollViewer scrollViewer)
            {
                const double autoScrollMargin = 30;
                const double autoScrollSpeed = 10;
                
                Point position = e.GetPosition(scrollViewer);
                
                if (position.Y < autoScrollMargin)
                {
                    StartAutoScroll(scrollViewer, -autoScrollSpeed);
                }
                else if (position.Y > scrollViewer.ActualHeight - autoScrollMargin)
                {
                    StartAutoScroll(scrollViewer, autoScrollSpeed);
                }
                else
                {
                    StopAutoScroll();
                }
            }
        }

        private void StartAutoScroll(ScrollViewer scrollViewer, double scrollAmount)
        {
            if (_autoScrollTimer != null && _currentScrollViewer == scrollViewer && _scrollAmount == scrollAmount)
            {
                return;
            }
            
            StopAutoScroll();
            
            _currentScrollViewer = scrollViewer;
            _scrollAmount = scrollAmount;
            
            _autoScrollTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            
            _autoScrollTimer.Tick += (s, e) =>
            {
                if (_currentScrollViewer != null)
                {
                    _currentScrollViewer.ScrollToVerticalOffset(_currentScrollViewer.VerticalOffset + _scrollAmount);
                }
            };
            
            _autoScrollTimer.Start();
        }

        private void StopAutoScroll()
        {
            if (_autoScrollTimer != null)
            {
                _autoScrollTimer.Stop();
                _autoScrollTimer = null;
                _currentScrollViewer = null;
                _scrollAmount = 0;
            }
        }

        #endregion

        public void Dispose()
        {
            StopAutoScroll();
        }
    }
}