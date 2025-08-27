using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using DesktopManager.Models;
using DesktopManager.Services;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;

namespace DesktopManager
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // 数据
        public ObservableCollection<IconGroup> SystemGroups { get; } = new ObservableCollection<IconGroup>();
        public ObservableCollection<IconGroup> CustomGroups { get; } = new ObservableCollection<IconGroup>();

        // 管理器
        private readonly TrayManager _trayManager;
        private readonly DragDropManager _dragDropManager;
        private readonly GroupManager _groupManager;
        private readonly IconManager _iconManager;
        private readonly NavigationManager _navigationManager;

        // 其他组件
        private bool _isExit = false;
        private FloatingBall _floatingBall;

        // 视图状态
        private bool _isMainViewVisible = true;
        public bool IsMainViewVisible
        {
            get => _isMainViewVisible;
            set
            {
                _isMainViewVisible = value;
                OnPropertyChanged();
            }
        }

        private bool _isSidebarVisible = false;
        public bool IsSidebarVisible
        {
            get => _isSidebarVisible;
            set
            {
                _isSidebarVisible = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SidebarWidth));
                OnPropertyChanged(nameof(SidebarAlignment));
                OnPropertyChanged(nameof(FloatingButtonAlignment));
                OnPropertyChanged(nameof(IsFloatingButtonVisible));
            }
        }

        private bool _isAddingGroup = false;
        public bool IsAddingGroup
        {
            get => _isAddingGroup;
            set
            {
                _isAddingGroup = value;
                OnPropertyChanged();
            }
        }

        // 分组折叠状态
        private bool _isSystemGroupsExpanded = true;
        public bool IsSystemGroupsExpanded
        {
            get => _isSystemGroupsExpanded;
            set
            {
                _isSystemGroupsExpanded = value;
                OnPropertyChanged();
            }
        }

        private bool _isCustomGroupsExpanded = true;
        public bool IsCustomGroupsExpanded
        {
            get => _isCustomGroupsExpanded;
            set
            {
                _isCustomGroupsExpanded = value;
                OnPropertyChanged();
            }
        }

        public double SidebarWidth => IsSidebarVisible ? 300 : 0;
        public HorizontalAlignment SidebarAlignment => IsSidebarVisible ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        public HorizontalAlignment FloatingButtonAlignment => IsSidebarVisible ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        public bool IsFloatingButtonVisible => !IsSidebarVisible;

        private string _versionText;
        public string VersionText
        {
            get => _versionText;
            set
            {
                _versionText = value;
                OnPropertyChanged();
            }
        }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;

            // 初始化管理器
            _trayManager = new TrayManager(RestoreFromTray, ExitApplication);
            _dragDropManager = new DragDropManager(SystemGroups, CustomGroups, SaveData);
            _groupManager = new GroupManager(CustomGroups, SaveData);
            _iconManager = new IconManager(CustomGroups, SaveData);
            _navigationManager = new NavigationManager(SystemGroups, CustomGroups, this);

            LoadData();
            CheckAutoStart();

            // 设置版本号
            VersionText = Services.VersionService.GetVersionString();

            this.Closing += MainWindow_Closing;

            // 初始化浮动球
            _floatingBall = new FloatingBall(this);
        }

        #region 数据加载和保存

        private void LoadData()
        {
            // 加载系统分组（从桌面图标创建）
            SystemGroups.Clear();
            var desktopIcons = IconService.GetDesktopIcons();

            // 过滤掉名为"desktop"的系统图标
            desktopIcons = desktopIcons.Where(icon => !string.Equals(icon.Name, "desktop", StringComparison.OrdinalIgnoreCase)).ToList();

            var groupedIcons = desktopIcons.GroupBy(icon => icon.Group);

            foreach (var group in groupedIcons)
            {
                var iconGroup = new IconGroup(group.Key);
                foreach (var icon in group)
                {
                    iconGroup.Icons.Add(icon);
                }
                SystemGroups.Add(iconGroup);
            }

            // 加载自定义分组
            LoadCustomGroups();
        }

        private void LoadCustomGroups()
        {
            CustomGroups.Clear();
            var dataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopManager", "groups.json");

            if (File.Exists(dataPath))
            {
                try
                {
                    var json = File.ReadAllText(dataPath);
                    var groups = JsonSerializer.Deserialize<IconGroup[]>(json);
                    if (groups != null)
                    {
                        foreach (var group in groups)
                        {
                            // 重新加载图标，因为Icon属性不会被序列化
                            foreach (var icon in group.Icons)
                            {
                                if (!string.IsNullOrEmpty(icon.IconPath))
                                {
                                    icon.Icon = IconService.GetFileIcon(icon.IconPath);
                                }
                            }
                            CustomGroups.Add(group);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载自定义分组时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void SaveData()
        {
            var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopManager");
            var dataPath = Path.Combine(dataDir, "groups.json");

            try
            {
                if (!Directory.Exists(dataDir))
                {
                    Directory.CreateDirectory(dataDir);
                }

                var json = JsonSerializer.Serialize(CustomGroups.ToArray(), new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(dataPath, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存数据时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region 窗口事件处理

        private void CheckAutoStart()
        {
            // 使用Loaded事件确保UI已加载完成后再设置控件状态
            this.Loaded += (s, e) =>
            {
                if (this.FindName("AutoStartToggle") is ToggleButton autoStartToggle)
                {
                    autoStartToggle.IsChecked = Services.AutoStartService.IsAutoStartEnabled();
                }
            };
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                this.Close();
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            // 隐藏窗口到托盘
            this.Hide();
            _trayManager?.ShowTrayIcon();

            // 显示浮动球
            if (_floatingBall != null)
            {
                _floatingBall.Show();
            }
        }

        private void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            if (_isExit)
            {
                // 用户选择退出，释放托盘图标资源
                try
                {
                    _trayManager?.Dispose();
                    _dragDropManager?.Dispose();
                    _floatingBall?.Close();
                }
                catch { }
                return;
            }

            // 否则取消关闭，最小化到托盘
            e.Cancel = true;
            this.Hide();
            _trayManager?.ShowTrayIcon();

            // 显示浮动球
            if (_floatingBall != null)
            {
                _floatingBall.Show();
            }
        }

        public void RestoreFromTray()
        {
            this.Show();
            if (this.WindowState == WindowState.Minimized)
            {
                this.WindowState = WindowState.Normal;
            }
            this.Activate();
            _trayManager?.HideTrayIcon();

            // 隐藏浮动球
            if (_floatingBall != null)
            {
                _floatingBall.Hide();
            }
        }

        /// <summary>
        /// 退出应用程序
        /// </summary>
        public void ExitApplication()
        {
            _isExit = true;
            _trayManager?.Dispose();
            Application.Current.Shutdown();
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("设置功能正在开发中...", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        #endregion

        #region UI控制事件

        private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
        {
            IsSidebarVisible = !IsSidebarVisible;
        }

        private void ToggleSystemGroups_Click(object sender, RoutedEventArgs e)
        {
            IsSystemGroupsExpanded = !IsSystemGroupsExpanded;
        }

        private void ToggleCustomGroups_Click(object sender, RoutedEventArgs e)
        {
            IsCustomGroupsExpanded = !IsCustomGroupsExpanded;
        }

        private void AutoStart_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton toggleButton)
            {
                bool isChecked = toggleButton.IsChecked ?? false;

                if (isChecked)
                {
                    Services.AutoStartService.EnableAutoStart();
                    // 验证设置是否成功
                    bool success = Services.AutoStartService.IsAutoStartEnabled();
                    if (!success)
                    {
                        MessageBox.Show("开机自启设置失败，请尝试以管理员身份运行应用程序", "设置失败", 
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        // 恢复UI状态
                        toggleButton.IsChecked = false;
                    }
                }
                else
                {
                    Services.AutoStartService.DisableAutoStart();
                }
            }
        }

        #endregion

        #region 分组管理事件

        private void AddCustomGroup_Click(object sender, RoutedEventArgs e)
        {
            _groupManager?.AddCustomGroup();
        }

        private void AddGroup_Click(object sender, RoutedEventArgs e)
        {
            // 显示添加分组输入框
            IsAddingGroup = true;

            // 确保在UI更新后聚焦到输入框
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (this.FindName("NewGroupNameTextBox") is TextBox textBox)
                {
                    textBox.Focus();
                }
            }), System.Windows.Threading.DispatcherPriority.Render);
        }

        private void CancelAddGroup_Click(object sender, RoutedEventArgs e)
        {
            // 隐藏添加分组输入框
            IsAddingGroup = false;
        }

        private void ConfirmAddGroup_Click(object sender, RoutedEventArgs e)
        {
            if (this.FindName("NewGroupNameTextBox") is TextBox textBox)
            {
                string groupName = textBox.Text.Trim();
                AddNewGroup(groupName);
            }
        }

        private void NewGroupNameTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                // 按下回车键时添加分组
                string groupName = (sender as TextBox).Text.Trim();
                AddNewGroup(groupName);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                // 按下ESC键时取消
                IsAddingGroup = false;
                e.Handled = true;
            }
        }

        private void AddNewGroup(string groupName)
        {
            var result = _groupManager?.AddNewGroup(groupName);
            if (!string.IsNullOrEmpty(result))
            {
                MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 隐藏添加分组输入框
            IsAddingGroup = false;
        }

        private void EditGroup_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is IconGroup group)
            {
                _groupManager?.EditGroup(group);
            }
        }

        private void RemoveGroup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.Tag is IconGroup group)
                {
                    _groupManager?.RemoveGroup(group);
                }
                else if (sender is Button btn && btn.CommandParameter is string groupName)
                {
                    _groupManager?.RemoveGroup(groupName);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"删除分组时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddIconToGroup_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is IconGroup group)
            {
                _groupManager?.AddIconToGroup(group, button);
            }
        }

        private void ToggleExpand_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is IconGroup group)
            {
                _navigationManager?.ToggleGroupExpansion(group);
                e.Handled = true;
            }
        }

        #endregion

        #region 图标管理事件

        private void Icon_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DesktopIcon icon)
            {
                _iconManager?.OpenIcon(icon);
            }
        }

        private void RemoveIcon_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DesktopIcon icon)
            {
                _iconManager?.RemoveIcon(icon);
            }
        }

        private void EditIcon_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DesktopIcon icon)
            {
                _iconManager?.EditIcon(icon, this);
            }
        }

        #endregion

        #region 导航事件

        private void GroupItem_Click(object sender, MouseButtonEventArgs e)
        {
            _navigationManager?.HandleGroupItemClick(sender);
            e.Handled = true;
        }

        /// <summary>
        /// 选择并展开指定分组，用于从悬浮球右键菜单跳转
        /// </summary>
        /// <param name="group">要选择的分组</param>
        public void SelectAndExpandGroup(IconGroup group)
        {
            if (CustomGroups.Contains(group))
            {
                IsCustomGroupsExpanded = true;
            }
            else if (SystemGroups.Contains(group))
            {
                IsSystemGroupsExpanded = true;
            }

            _navigationManager?.SelectAndExpandGroup(group);
        }

        #endregion

        #region 拖拽事件

        private void GroupBorder_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            _dragDropManager?.HandleGroupPreviewMouseDown(sender, e);
        }

        private void GroupBorder_DragOver(object sender, DragEventArgs e)
        {
            _dragDropManager?.HandleGroupDragOver(sender, e);
        }

        private void GroupBorder_Drop(object sender, DragEventArgs e)
        {
            _dragDropManager?.HandleGroupDrop(sender, e);
        }

        private void Icon_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragDropManager?.HandleIconPreviewMouseDown(sender, e);
        }

        private void Icon_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            _dragDropManager?.HandleIconPreviewMouseMove(sender, e);
        }

        private void Icon_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            _dragDropManager?.HandleIconPreviewMouseUp(sender, e);
        }

        private void IconsPanel_DragOver(object sender, DragEventArgs e)
        {
            _dragDropManager?.HandleIconsPanelDragOver(sender, e);
        }

        private void IconsPanel_Drop(object sender, DragEventArgs e)
        {
            _dragDropManager?.HandleIconsPanelDrop(sender, e);
        }

        private void ScrollViewer_PreviewDragOver(object sender, DragEventArgs e)
        {
            _dragDropManager?.HandleScrollViewerPreviewDragOver(sender, e);
        }

        #endregion

        #region 其他功能

        private void ImportIcons_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 重新加载桌面图标
                SystemGroups.Clear();
                var desktopIcons = IconService.GetDesktopIcons();

                // 过滤掉名为"desktop"的系统图标
                desktopIcons = desktopIcons.Where(icon => !string.Equals(icon.Name, "desktop", StringComparison.OrdinalIgnoreCase)).ToList();

                var groupedIcons = desktopIcons.GroupBy(icon => icon.Group);

                foreach (var group in groupedIcons)
                {
                    var iconGroup = new IconGroup(group.Key);
                    foreach (var icon in group)
                    {
                        iconGroup.Icons.Add(icon);
                    }
                    SystemGroups.Add(iconGroup);
                }

                MessageBox.Show("已成功导入桌面图标", "导入成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入桌面图标时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion
    }
}