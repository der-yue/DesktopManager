using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DesktopManager.Models;
using DesktopManager.Services;

namespace DesktopManager
{
    /// <summary>
    /// SidebarWindow.xaml 的交互逻辑
    /// </summary>
    public partial class SidebarWindow : Window
    {
        private MainWindow _mainWindow;
        private FloatingBall _floatingBall;
        
        public SidebarWindow(MainWindow mainWindow, ObservableCollection<IconGroup> customGroups, FloatingBall floatingBall)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            _floatingBall = floatingBall;
            
            // 设置窗口位置在屏幕右侧
            var screenWidth = SystemParameters.PrimaryScreenWidth;
            var screenHeight = SystemParameters.PrimaryScreenHeight;
            Left = screenWidth - Width;
            Top = (screenHeight - Height) / 2;
            
            // 绑定自定义分组数据
            GroupsItemsControl.ItemsSource = customGroups;
            
            // 添加窗口关闭事件，当窗口关闭时显示悬浮球
            this.Closed += SidebarWindow_Closed;
            
            // 添加点击事件，当点击窗口外部时关闭窗口
            this.Deactivated += SidebarWindow_Deactivated;
        }
        
        private void SidebarWindow_Closed(object sender, EventArgs e)
        {
            // 显示悬浮球
            _floatingBall.Show();
        }
        
        private bool _isClosing = false;
        
        private void SidebarWindow_Deactivated(object sender, EventArgs e)
        {
            // 当窗口失去焦点时关闭窗口，但避免重复关闭
            if (!_isClosing)
            {
                _isClosing = true;
                this.Close();
            }
        }
        
        private void ToggleExpand_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is IconGroup group)
            {
                group.IsExpanded = !group.IsExpanded;
            }
        }
        
        private void Icon_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DesktopIcon icon)
            {
                // 打开图标对应的文件或应用程序
                IconService.OpenFile(icon.Path);
            }
        }
    }
}