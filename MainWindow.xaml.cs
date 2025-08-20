using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DesktopManager.Models;
using DesktopManager.Services;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;

namespace DesktopManager
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        // 数据
        public ObservableCollection<IconGroup> SystemGroups { get; } = new ObservableCollection<IconGroup>();
        public ObservableCollection<IconGroup> CustomGroups { get; } = new ObservableCollection<IconGroup>();

        // 系统托盘相关
        private readonly WinForms.NotifyIcon _notifyIcon;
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
        
        
        
        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            
            LoadData();
            CheckAutoStart();

            // 初始化系统托盘图标
            _notifyIcon = new WinForms.NotifyIcon();
            try
            {
                var asmPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                System.Drawing.Icon trayIcon = null;
                try
                {
                    trayIcon = System.Drawing.Icon.ExtractAssociatedIcon(asmPath);
                }
                catch
                {
                    trayIcon = System.Drawing.SystemIcons.Application;
                }

                _notifyIcon.Icon = trayIcon;
            }
            catch
            {
                _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
            }

            _notifyIcon.Visible = false;
            _notifyIcon.Text = "桌面管理器";
            _notifyIcon.DoubleClick += (s, e) => RestoreFromTray();

            var menu = new WinForms.ContextMenuStrip();
            var openItem = new WinForms.ToolStripMenuItem("打开");
            openItem.Click += (s, e) => RestoreFromTray();
            var exitItem = new WinForms.ToolStripMenuItem("退出");
            exitItem.Click += (s, e) =>
            {
                _isExit = true;
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
                Application.Current.Dispatcher.Invoke(() => this.Close());
            };
            menu.Items.Add(openItem);
            menu.Items.Add(exitItem);
            _notifyIcon.ContextMenuStrip = menu;

            this.Closing += MainWindow_Closing;
            
            // 初始化浮动球
            _floatingBall = new FloatingBall(this);
        }
        
        private void LoadData()
        {
            // 加载系统分组（从桌面图标创建）
            SystemGroups.Clear();
            var desktopIcons = IconService.GetDesktopIcons();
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
        
        private void CheckAutoStart()
        {
            // 使用Loaded事件确保UI已加载完成后再设置控件状态
            this.Loaded += (s, e) =>
            {
                try
                {
                    using var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false);
                    var value = key?.GetValue("DesktopManager");
                    if (this.FindName("AutoStartToggle") is ToggleButton autoStartToggle)
                    {
                        autoStartToggle.IsChecked = value != null;
                    }
                }
                catch (Exception)
                {
                    if (this.FindName("AutoStartToggle") is ToggleButton autoStartToggle)
                    {
                        autoStartToggle.IsChecked = false;
                    }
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
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = true;
                try
                {
                    _notifyIcon.ShowBalloonTip(1500, "桌面管理器", "程序已最小化到系统托盘，双击图标恢复。", WinForms.ToolTipIcon.Info);
                }
                catch { }
            }
            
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
                    _notifyIcon?.Dispose();
                    _floatingBall?.Close();
                }
                catch { }
                return;
            }

            // 否则取消关闭，最小化到托盘
            e.Cancel = true;
            this.Hide();
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = true;
                try
                {
                    _notifyIcon.ShowBalloonTip(1500, "桌面管理器", "程序已最小化到系统托盘，双击图标恢复。", WinForms.ToolTipIcon.Info);
                }
                catch { }
            }
            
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
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
            }
            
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
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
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
        
        private void AddCustomGroup_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new InputDialog("新建分组", "请输入分组名称：");
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.InputText))
            {
                var newGroup = new IconGroup(dialog.InputText);
                CustomGroups.Add(newGroup);
                SaveData();
            }
        }
        
        private void AddGroup_Click(object sender, RoutedEventArgs e)
        {
            // 显示添加分组输入框
            IsAddingGroup = true;
            
            // 确保在UI更新后聚焦到输入框
            Dispatcher.BeginInvoke(new Action(() => {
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
            if (string.IsNullOrWhiteSpace(groupName))
            {
                MessageBox.Show("请输入分组名称", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            
            // 检查分组名称是否已存在
            if (CustomGroups.Any(g => g.Name == groupName))
            {
                MessageBox.Show("分组名称已存在", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            
            // 创建并添加新分组
            var newGroup = new IconGroup(groupName);
            CustomGroups.Add(newGroup);
            SaveData();
            
            // 隐藏添加分组输入框
            IsAddingGroup = false;
        }
        
        private void EditGroup_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is IconGroup group)
            {
                var dialog = new InputDialog("编辑分组", "请输入新的分组名称：", group.Name);
                if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.InputText))
                {
                    group.Name = dialog.InputText;
                    SaveData();
                }
            }
        }
        
        private void AddIconToGroup_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is IconGroup group)
            {
                // 创建选择菜单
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
                        foreach (var fileName in openFileDialog.FileNames)
                        {
                            var icon = new DesktopIcon
                            {
                                Name = Path.GetFileNameWithoutExtension(fileName),
                                Path = fileName,
                                IconPath = fileName,
                                Icon = IconService.GetFileIcon(fileName)
                            };
                            
                            group.Icons.Add(icon);
                        }
                        
                        SaveData();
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
                        var icon = new DesktopIcon
                        {
                            Name = Path.GetFileName(folderPath),
                            Path = folderPath,
                            IconPath = folderPath,
                            Icon = IconService.GetFolderIcon()
                        };
                        
                        group.Icons.Add(icon);
                        SaveData();
                    }
                };
                contextMenu.Items.Add(folderMenuItem);
                
                // 显示上下文菜单
                contextMenu.PlacementTarget = button;
                contextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
                contextMenu.IsOpen = true;
            }
        }
        
        private void ImportIcons_Click(object sender, RoutedEventArgs e)
        {
            // 创建选择菜单
            var contextMenu = new ContextMenu();
            
            // 添加文件选项
            var fileMenuItem = new MenuItem { Header = "导入文件" };
            fileMenuItem.Click += (s, args) => 
            {
                var openFileDialog = new OpenFileDialog
                {
                    Filter = "可执行文件|*.exe|快捷方式|*.lnk|所有文件|*.*",
                    Multiselect = true
                };
                
                if (openFileDialog.ShowDialog() == true)
                {
                    var dialog = new InputDialog("新建分组", "请输入分组名称：");
                    if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.InputText))
                    {
                        var newGroup = new IconGroup(dialog.InputText);
                        
                        foreach (var fileName in openFileDialog.FileNames)
                        {
                            var icon = new DesktopIcon
                            {
                                Name = Path.GetFileNameWithoutExtension(fileName),
                                Path = fileName,
                                IconPath = fileName,
                                Icon = IconService.GetFileIcon(fileName)
                            };
                            
                            newGroup.Icons.Add(icon);
                        }
                        
                        CustomGroups.Add(newGroup);
                        SaveData();
                    }
                }
            };
            contextMenu.Items.Add(fileMenuItem);
            
            // 添加文件夹选项
            var folderMenuItem = new MenuItem { Header = "导入文件夹" };
            folderMenuItem.Click += (s, args) => 
            {
                var folderDialog = new WinForms.FolderBrowserDialog
                {
                    Description = "选择要导入的文件夹",
                    UseDescriptionForTitle = true,
                    ShowNewFolderButton = true
                };
                
                if (folderDialog.ShowDialog() == WinForms.DialogResult.OK)
                {
                    var dialog = new InputDialog("新建分组", "请输入分组名称：");
                    if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.InputText))
                    {
                        var newGroup = new IconGroup(dialog.InputText);
                        var folderPath = folderDialog.SelectedPath;
                        
                        var icon = new DesktopIcon
                        {
                            Name = Path.GetFileName(folderPath),
                            Path = folderPath,
                            IconPath = folderPath,
                            Icon = IconService.GetFolderIcon()
                        };
                        
                        newGroup.Icons.Add(icon);
                        CustomGroups.Add(newGroup);
                        SaveData();
                    }
                }
            };
            contextMenu.Items.Add(folderMenuItem);
            
            // 显示上下文菜单
            if (sender is Button button)
            {
                contextMenu.PlacementTarget = button;
                contextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
                contextMenu.IsOpen = true;
            }
        }
        
        private void AutoStart_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton toggleButton)
            {
                bool isChecked = toggleButton.IsChecked ?? false;
                SetAutoStart(isChecked);
            }
        }
        
        private static void SetAutoStart(bool enable)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                if (key != null)
                {
                    if (enable)
                    {
                        var exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                        if (exePath.EndsWith(".dll"))
                        {
                            exePath = exePath.Replace(".dll", ".exe");
                        }
                        key.SetValue("DesktopManager", exePath);
                    }
                    else
                    {
                        key.DeleteValue("DesktopManager", false);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"设置开机自启时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void Icon_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DesktopIcon icon)
            {
                IconService.OpenFile(icon.Path);
            }
        }
        
        private void RemoveIcon_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DesktopIcon icon)
            {
                // 在自定义分组中查找包含此图标的分组
                IconGroup group = null;
                foreach (var customGroup in CustomGroups)
                {
                    if (customGroup.Icons.Contains(icon))
                    {
                        group = customGroup;
                        break;
                    }
                }
                
                if (group != null)
                {
                    if (MessageBox.Show($"确定要删除图标\"{icon.Name}\"吗？", "确认删除", 
                        MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        group.Icons.Remove(icon);
                        SaveData();
                    }
                }
                else
                {
                    MessageBox.Show($"无法找到图标\"{icon.Name}\"所属的分组。", "错误", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        
        private void EditIcon_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DesktopIcon icon)
            {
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
                    Owner = this,
                    ResizeMode = ResizeMode.NoResize,
                    WindowStyle = WindowStyle.ToolWindow
                };
                
                cancelButton.Click += (s, args) => dialog.DialogResult = false;
                saveButton.Click += (s, args) =>
                {
                    icon.Name = nameTextBox.Text;
                    icon.Path = pathTextBox.Text;
                    SaveData();
                    dialog.DialogResult = true;
                };
                
                dialog.Content = panel;
                dialog.ShowDialog();
            }
        }
        
        private void RemoveGroup_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is IconGroup group)
            {
                if (MessageBox.Show($"确定要删除分组\"{group.Name}\"吗？", "确认删除",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    CustomGroups.Remove(group);
                    SaveData();
                }
            }
        }
        
        private void ToggleExpand_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is IconGroup group)
            {
                group.IsExpanded = !group.IsExpanded;
                e.Handled = true;
            }
        }
        
        private void GroupItem_Click(object sender, MouseButtonEventArgs e)
        {
            // 获取分组对象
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
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    // 查找右侧ScrollViewer中的所有ItemsControl
                    if (this.FindName("RightContentScrollViewer") is ScrollViewer scrollViewer && scrollViewer.Content is StackPanel stackPanel)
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
                }), System.Windows.Threading.DispatcherPriority.Loaded);
                
                e.Handled = true;
            }
        }
        
        /// <summary>
        /// 选择并展开指定分组，用于从悬浮球右键菜单跳转
        /// </summary>
        /// <param name="group">要选择的分组</param>
        public void SelectAndExpandGroup(IconGroup group)
        {
            if (group == null) return;
            
            // 确保分组是展开的
            group.IsExpanded = true;
            
            // 如果是自定义分组，确保自定义分组列表是展开的
            if (CustomGroups.Contains(group))
            {
                IsCustomGroupsExpanded = true;
            }
            else if (SystemGroups.Contains(group))
            {
                IsSystemGroupsExpanded = true;
            }
            
            // 延迟执行，确保UI已更新
            Dispatcher.BeginInvoke(new Action(() =>
            {
                // 查找右侧ScrollViewer中的所有ItemsControl
                if (this.FindName("RightContentScrollViewer") is ScrollViewer scrollViewer && scrollViewer.Content is StackPanel stackPanel)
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
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }
        
        #region INotifyPropertyChanged
        
        public event PropertyChangedEventHandler PropertyChanged;
        
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        
        #endregion
    }
    
    public class InputDialog : Window
    {
        private readonly TextBox inputTextBox;
        
        public string InputText => inputTextBox.Text;
        
        public InputDialog(string title, string prompt, string defaultText = "")
        {
            Title = title;
            Width = 300;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            WindowStyle = WindowStyle.ToolWindow;
            
            var grid = new Grid { Margin = new Thickness(10) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            
            var promptText = new TextBlock { Text = prompt, Margin = new Thickness(0, 0, 0, 5) };
            Grid.SetRow(promptText, 0);
            
            inputTextBox = new TextBox { Text = defaultText, Margin = new Thickness(0, 0, 0, 10) };
            Grid.SetRow(inputTextBox, 1);
            
            var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancelButton = new Button { Content = "取消", Width = 75, Margin = new Thickness(5, 0, 0, 0) };
            var okButton = new Button { Content = "确定", Width = 75, Margin = new Thickness(5, 0, 0, 0), IsDefault = true };
            
            cancelButton.Click += (s, e) => DialogResult = false;
            okButton.Click += (s, e) => DialogResult = true;
            
            buttonPanel.Children.Add(cancelButton);
            buttonPanel.Children.Add(okButton);
            Grid.SetRow(buttonPanel, 2);
            
            grid.Children.Add(promptText);
            grid.Children.Add(inputTextBox);
            grid.Children.Add(buttonPanel);
            
            Content = grid;
            
            Loaded += (s, e) => inputTextBox.Focus();
        }
    }
}