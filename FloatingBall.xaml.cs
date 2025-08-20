using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
using DesktopManager.Models;

namespace DesktopManager
{
    public partial class FloatingBall : Window
    {
        private MainWindow _mainWindow;
        private Ellipse _ball;
        private bool _isDragging = false;
        private Point _startPoint;
        private bool _isClick = true; // 新增标志，用于区分点击和拖拽
        private ContextMenu _contextMenu;

        public FloatingBall(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            
            // 设置初始位置在屏幕右下角
            var screenWidth = SystemParameters.PrimaryScreenWidth;
            var screenHeight = SystemParameters.PrimaryScreenHeight;
            Left = screenWidth - Width - 20;
            Top = screenHeight - Height - 100;
            
            // 在代码中查找Ball控件
            Loaded += FloatingBall_Loaded;
            
            // 为窗口添加鼠标事件
            this.MouseLeftButtonDown += FloatingBall_MouseLeftButtonDown;
            this.MouseLeftButtonUp += FloatingBall_MouseLeftButtonUp;
            this.MouseMove += FloatingBall_MouseMove;
            this.MouseRightButtonDown += FloatingBall_MouseRightButtonDown;
            
            // 初始化右键菜单
            InitializeContextMenu();
        }
        
        private void InitializeContextMenu()
        {
            _contextMenu = new ContextMenu();
            
            // 添加"打开主界面"菜单项
            var openMainItem = new MenuItem { Header = "打开主界面" };
            openMainItem.Click += (s, e) => 
            {
                _mainWindow.RestoreFromTray();
                Hide();
            };
            _contextMenu.Items.Add(openMainItem);
            
            // 添加分隔符
            _contextMenu.Items.Add(new Separator());
            
            // 为右键菜单设置打开前事件，动态加载自定义分组
            _contextMenu.Opened += ContextMenu_Opened;
            
            // 添加分隔符
            _contextMenu.Items.Add(new Separator());
            
            // 添加"退出应用"菜单项
            var exitItem = new MenuItem { Header = "退出应用" };
            exitItem.Click += (s, e) => 
            {
                // 设置退出标志并关闭主窗口
                if (_mainWindow != null)
                {
                    _mainWindow.ExitApplication();
                }
            };
            _contextMenu.Items.Add(exitItem);
        }
        
        private void ContextMenu_Opened(object sender, RoutedEventArgs e)
        {
            // 保存退出应用菜单项的引用
            MenuItem exitItem = null;
            if (_contextMenu.Items.Count > 3)
            {
                exitItem = _contextMenu.Items[_contextMenu.Items.Count - 1] as MenuItem;
            }
            
            // 移除旧的自定义分组菜单项和分隔符（保留"打开主界面"和第一个分隔符）
            while (_contextMenu.Items.Count > 2)
            {
                _contextMenu.Items.RemoveAt(2);
            }
            
            // 从MainWindow获取自定义分组列表
            List<IconGroup> customGroups = new List<IconGroup>(_mainWindow.CustomGroups);
            
            if (customGroups.Count > 0)
            {
                foreach (var group in customGroups)
                {
                    var groupItem = new MenuItem { Header = group.Name, Tag = group };
                    groupItem.Click += CustomGroup_Click;
                    _contextMenu.Items.Add(groupItem);
                }
            }
            else
            {
                var noGroupItem = new MenuItem { Header = "暂无自定义分组", IsEnabled = false };
                _contextMenu.Items.Add(noGroupItem);
            }
            
            // 添加分隔符
            _contextMenu.Items.Add(new Separator());
            
            // 重新添加"退出应用"菜单项
            if (exitItem != null)
            {
                _contextMenu.Items.Add(exitItem);
            }
            else
            {
                // 如果没有找到原来的退出菜单项，创建一个新的
                var newExitItem = new MenuItem { Header = "退出应用" };
                newExitItem.Click += (s, args) => 
                {
                    if (_mainWindow != null)
                    {
                        _mainWindow.ExitApplication();
                    }
                };
                _contextMenu.Items.Add(newExitItem);
            }
        }
        
        private void CustomGroup_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.Tag is IconGroup selectedGroup)
            {
                // 收起所有分组
                foreach (var group in _mainWindow.CustomGroups)
                {
                    group.IsExpanded = false;
                }
                
                // 只展开选中的分组
                selectedGroup.IsExpanded = true;
                
                // 显示侧边栏
                ShowSidebarWithGroup(selectedGroup);
            }
        }
        
        private void ShowSidebarWithGroup(IconGroup selectedGroup)
        {
            // 如果侧边栏已经显示，则关闭它
            if (_sidebarWindow != null && _sidebarWindow.IsVisible)
            {
                _sidebarWindow.Close();
                _sidebarWindow = null;
            }
            
            // 创建并显示侧边栏
            _sidebarWindow = new SidebarWindow(_mainWindow, _mainWindow.CustomGroups, this);
            
            // 隐藏悬浮球
            this.Hide();
            
            // 显示侧边栏
            _sidebarWindow.Show();
        }

        private void FloatingBall_Loaded(object sender, RoutedEventArgs e)
        {
            _ball = FindName("Ball") as Ellipse;
            if (_ball != null)
            {
                _ball.MouseEnter += (s, args) => _ball.Opacity = 1.0;
                _ball.MouseLeave += (s, args) => { if (!_isDragging) _ball.Opacity = 0.8; };
            }
        }

        private void FloatingBall_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _isDragging = true;
            _isClick = true; // 初始假设是点击
            _startPoint = e.GetPosition(null);
            e.Handled = true;
        }

        private void FloatingBall_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isDragging)
            {
                Point currentPosition = e.GetPosition(null);
                
                // 如果移动距离超过阈值，标记为拖拽而非点击
                if (_isClick && 
                    (Math.Abs(currentPosition.X - _startPoint.X) > 3 || 
                     Math.Abs(currentPosition.Y - _startPoint.Y) > 3))
                {
                    _isClick = false;
                    try
                    {
                        this.DragMove(); // 开始拖拽
                    }
                    catch
                    {
                        // 忽略可能的异常
                    }
                }
                
                e.Handled = true;
            }
        }

        private void FloatingBall_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // 如果是点击（没有移动或移动很小）
            if (_isDragging && _isClick)
            {
                // 显示侧边栏
                ShowSidebar();
            }
            
            _isDragging = false;
            e.Handled = true;
        }
        
        private SidebarWindow _sidebarWindow;
        
        private void ShowSidebar()
        {
            // 如果侧边栏已经显示，则关闭它
            if (_sidebarWindow != null && _sidebarWindow.IsVisible)
            {
                _sidebarWindow.Close();
                _sidebarWindow = null;
                return;
            }
            
            // 创建并显示侧边栏
            _sidebarWindow = new SidebarWindow(_mainWindow, _mainWindow.CustomGroups, this);
            
            // 隐藏悬浮球
            this.Hide();
            
            // 显示侧边栏
            _sidebarWindow.Show();
        }
        
        private void FloatingBall_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 显示右键菜单
            _contextMenu.IsOpen = true;
            e.Handled = true;
        }
    }
}
