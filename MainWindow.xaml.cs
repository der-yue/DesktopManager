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
using System.Windows.Threading;
using DesktopManager.Models;
using DesktopManager.Services;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;
using System.Windows.Documents;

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

        // 系统托盘相关
        private readonly WinForms.NotifyIcon _notifyIcon;
        private bool _isExit = false;
        private FloatingBall _floatingBall;

        // 拖拽相关
        private DispatcherTimer _autoScrollTimer;
        private ScrollViewer _currentScrollViewer;
        private double _scrollAmount = 0;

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

        private void GroupBorder_DragOver(object sender, DragEventArgs e)
        {
            // 检查是否可以接受拖放
            if (e.Data.GetDataPresent(typeof(IconGroup)) || e.Data.GetDataPresent(typeof(DesktopIcon)))
            {
                // 设置拖放效果为移动
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
                
                // 调试信息
                Debug.WriteLine("GroupBorder_DragOver: 接受拖放");
            }
            else
            {
                e.Effects = DragDropEffects.None;
                Debug.WriteLine("GroupBorder_DragOver: 拒绝拖放，数据类型不匹配");
            }
        }

        private void GroupBorder_Drop(object sender, DragEventArgs e)
        {
            Debug.WriteLine("GroupBorder_Drop: 开始处理拖放");
            
            // 处理自定义分组的拖放排序
            if (e.Data.GetDataPresent(typeof(IconGroup)) && sender is Border groupBorder && groupBorder.DataContext is IconGroup groupTargetGroup)
            {
                Debug.WriteLine("GroupBorder_Drop: 检测到分组拖放");
                var sourceGroup = e.Data.GetData(typeof(IconGroup)) as IconGroup;
                if (sourceGroup != null && CustomGroups.Contains(sourceGroup) && CustomGroups.Contains(groupTargetGroup))
                {
                    try
                    {
                        // 如果是同一个分组，不做任何操作
                        if (sourceGroup == groupTargetGroup)
                        {
                            Debug.WriteLine("GroupBorder_Drop: 同一分组，忽略操作");
                            return;
                        }

                        Debug.WriteLine($"GroupBorder_Drop: 移动分组 '{sourceGroup.Name}' 到 '{groupTargetGroup.Name}' 之前/后");
                        
                        // 获取源分组和目标分组的索引
                        int sourceIndex = CustomGroups.IndexOf(sourceGroup);
                        int targetIndex = CustomGroups.IndexOf(groupTargetGroup);

                        // 移除源分组
                        CustomGroups.Remove(sourceGroup);

                        // 插入到目标位置
                        CustomGroups.Insert(targetIndex, sourceGroup);

                        // 保存数据
                        SaveData();
                        Debug.WriteLine("GroupBorder_Drop: 分组排序完成并保存");
                        return;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"分组排序出错: {ex.Message}");
                        MessageBox.Show($"分组排序出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
            }

            // 处理图标拖放
            if (e.Data.GetDataPresent(typeof(DesktopIcon)))
            {
                Debug.WriteLine("GroupBorder_Drop: 检测到图标拖放");
                IconGroup iconTargetGroup = null;
                
                // 根据sender类型获取目标分组
                if (sender is Border iconBorder && iconBorder.DataContext is IconGroup group1)
                {
                    iconTargetGroup = group1;
                    Debug.WriteLine($"GroupBorder_Drop: 目标分组(Border): {group1.Name}");
                }
                else if (sender is ItemsControl itemsControl && itemsControl.Tag is IconGroup group2)
                {
                    iconTargetGroup = group2;
                    Debug.WriteLine($"GroupBorder_Drop: 目标分组(ItemsControl): {group2.Name}");
                }
                
                if (iconTargetGroup != null)
                {
                    var icon = e.Data.GetData(typeof(DesktopIcon)) as DesktopIcon;
                    Debug.WriteLine($"GroupBorder_Drop: 拖放图标: {(icon != null ? icon.Name : "null")}");
                    if (icon != null)
                    {
                        try
                        {
                            // 查找图标所属的分组
                            IconGroup sourceGroup = null;
                            bool isSystemIcon = false;
                            
                            // 先检查系统分组
                            foreach (var group in SystemGroups)
                            {
                                if (group.Icons.Contains(icon))
                                {
                                    sourceGroup = group;
                                    isSystemIcon = true;
                                    break;
                                }
                            }
                            
                            // 如果不在系统分组中，检查自定义分组
                            if (sourceGroup == null)
                            {
                                foreach (var group in CustomGroups)
                                {
                                    if (group.Icons.Contains(icon))
                                    {
                                        sourceGroup = group;
                                        break;
                                    }
                                }
                            }
                            
                            // 如果找到了源分组
                            if (sourceGroup != null)
                            {
                                // 检查目标分组是否为系统分组
                                bool isTargetSystemGroup = SystemGroups.Contains(iconTargetGroup);
                                
                                // 如果目标是系统分组，不允许拖入
                                if (isTargetSystemGroup)
                                {
                                    MessageBox.Show("不能将图标拖入系统分组", "操作限制", MessageBoxButton.OK, MessageBoxImage.Information);
                                    return;
                                }
                                
                                // 如果是同一个分组内的拖放，不做任何操作（因为左侧分组只显示名称，不需要排序）
                                if (sourceGroup == iconTargetGroup)
                                {
                                    return;
                                }
                                // 如果是不同分组之间的拖放
                                else
                                {
                                    // 如果是系统图标拖到自定义分组，执行复制操作
                                    if (isSystemIcon)
                                    {
                                        // 检查目标分组中是否已存在相同路径的图标
                                        if (iconTargetGroup.Icons.Any(i => string.Equals(i.Path, icon.Path, StringComparison.OrdinalIgnoreCase)))
                                        {
                                            MessageBox.Show($"图标 \"{icon.Name}\" 已存在于目标分组中", "重复图标", MessageBoxButton.OK, MessageBoxImage.Information);
                                            return;
                                        }
                                        
                                        // 创建图标的副本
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
                                        
                                        // 添加到目标分组
                                        iconTargetGroup.Icons.Add(iconCopy);
                                    }
                                    // 如果是自定义分组的图标拖到其他自定义分组，执行移动操作
                                    else
                                    {
                                        // 检查目标分组中是否已存在相同路径的图标
                                        if (iconTargetGroup.Icons.Any(i => string.Equals(i.Path, icon.Path, StringComparison.OrdinalIgnoreCase)))
                                        {
                                            MessageBox.Show($"图标 \"{icon.Name}\" 已存在于目标分组中", "重复图标", MessageBoxButton.OK, MessageBoxImage.Information);
                                            return;
                                        }
                                        
                                        // 从源分组中移除图标
                                        sourceGroup.Icons.Remove(icon);
                                        
                                        // 添加到目标分组
                                        iconTargetGroup.Icons.Add(icon);
                                    }
                                    
                                    // 保存数据
                                    SaveData();
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"拖放操作出错: {ex.Message}");
                            MessageBox.Show($"拖放操作出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;

            LoadData();
            CheckAutoStart();

            // 设置版本号
            VersionText = Services.VersionService.GetVersionString();

            // 初始化系统托盘图标
            _notifyIcon = new WinForms.NotifyIcon();
            try
            {
                // 直接从资源加载图标
                var iconUri = new Uri("pack://application:,,,/Resources/favicon.ico", UriKind.Absolute);
                var iconStream = Application.GetResourceStream(iconUri)?.Stream;
                if (iconStream != null)
                {
                    _notifyIcon.Icon = new System.Drawing.Icon(iconStream);
                }
                else
                {
                    // 回退方法：尝试从程序集路径提取图标
                    var asmPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                    _notifyIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(asmPath);
                }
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
                        int addedCount = 0;
                        int skippedCount = 0;
                        
                        foreach (var fileName in openFileDialog.FileNames)
                        {
                            // 检查分组中是否已存在相同路径的图标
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
                            SaveData();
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
                        
                        // 检查分组中是否已存在相同路径的图标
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

        private void AutoStart_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton toggleButton)
            {
                bool isChecked = toggleButton.IsChecked ?? false;

                if (isChecked)
                {
                    Services.AutoStartService.EnableAutoStart();
                }
                else
                {
                    Services.AutoStartService.DisableAutoStart();
                }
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
            try
            {
                if (sender is Button button && button.Tag is IconGroup group)
                {
                    // 显示确认对话框
                    if (MessageBox.Show($"确定要删除分组\"{group.Name}\"吗？", "确认删除",
                        MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        // 从自定义分组集合中移除
                        CustomGroups.Remove(group);
                        SaveData();
                    }
                }
                else if (sender is Button btn && btn.CommandParameter is string groupName)
                {
                    // 显示确认对话框
                    if (MessageBox.Show($"确定要删除分组\"{groupName}\"吗？", "确认删除",
                        MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        // 查找要删除的分组
                        for (int i = CustomGroups.Count - 1; i >= 0; i--)
                        {
                            if (CustomGroups[i].Name == groupName)
                            {
                                CustomGroups.RemoveAt(i);
                                SaveData();
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"删除分组时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 用于跟踪拖放操作的变量
        private Point _dragStartPoint;
        private bool _isDragging = false;
        private Border _dragSource = null;

        private void GroupBorder_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            // 只处理自定义分组的拖拽
            if (e.LeftButton == MouseButtonState.Pressed && sender is Border border && border.DataContext is IconGroup group)
            {
                // 只允许拖拽自定义分组
                if (CustomGroups.Contains(group))
                {
                    // 记录鼠标按下的位置和源对象，但不立即开始拖放
                    _dragStartPoint = e.GetPosition(null);
                    _dragSource = border;
                    
                    // 不要在这里设置 e.Handled = true，这样点击事件仍然可以触发
                    
                    // 添加鼠标移动和释放事件处理
                    border.MouseMove += Border_MouseMove;
                    border.MouseUp += Border_MouseUp;
                }
            }
        }
        
        private void Border_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && _dragSource != null && !_isDragging)
            {
                // 计算移动距离，只有超过阈值才开始拖放
                Point currentPosition = e.GetPosition(null);
                Vector diff = _dragStartPoint - currentPosition;
                
                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    // 标记为正在拖放
                    _isDragging = true;
                    
                    // 移除事件处理器
                    _dragSource.MouseMove -= Border_MouseMove;
                    _dragSource.MouseUp -= Border_MouseUp;
                    
                    try
                    {
                        // 开始拖放操作 - 修复数据格式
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
                        // 重置状态
                        _isDragging = false;
                        _dragSource = null;
                    }
                }
            }
        }
        
        private void Border_MouseUp(object sender, MouseButtonEventArgs e)
        {
            // 清理事件和状态
            if (_dragSource != null)
            {
                _dragSource.MouseMove -= Border_MouseMove;
                _dragSource.MouseUp -= Border_MouseUp;
                _dragSource = null;
            }
            _isDragging = false;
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

        // 用于跟踪图标拖放操作的变量
        private Point _iconDragStartPoint;
        private bool _isIconDragging = false;
        private Button _iconDragSource = null;

        /// <summary>
        /// 处理图标拖拽开始事件
        /// </summary>
        private void Icon_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Button button && button.Tag is DesktopIcon icon)
            {
                // 记录起始点和源按钮
                _iconDragStartPoint = e.GetPosition(null);
                _iconDragSource = button;
                _isIconDragging = false;
            }
        }
        
        private void Icon_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && _iconDragSource != null && !_isIconDragging)
            {
                // 计算移动距离
                Point currentPosition = e.GetPosition(null);
                Vector diff = _iconDragStartPoint - currentPosition;
                
                // 如果移动距离超过阈值，开始拖拽
                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    // 标记为正在拖拽
                    _isIconDragging = true;
                    
                    // 开始拖拽
                    if (_iconDragSource.Tag is DesktopIcon icon)
                    {
                        try
                        {
                            Debug.WriteLine($"开始拖拽图标: {icon.Name}");
                            
                            // 创建数据对象
                            DataObject data = new DataObject();
                            data.SetData(typeof(DesktopIcon), icon);
                            
                            // 开始拖拽操作
                            DragDropEffects result = DragDrop.DoDragDrop(_iconDragSource, data, DragDropEffects.Copy | DragDropEffects.Move);
                            
                            Debug.WriteLine($"拖拽结果: {result}");
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"拖拽操作失败: {ex.Message}");
                        }
                        finally
                        {
                            // 重置状态
                            _isIconDragging = false;
                            _iconDragSource = null;
                        }
                    }
                }
            }
        }
        
        private void Icon_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            // 重置拖拽状态
            _iconDragSource = null;
            _isIconDragging = false;
        }

        /// <summary>
        /// 处理图标面板的拖动悬停事件
        /// </summary>
        private void IconsPanel_DragOver(object sender, DragEventArgs e)
        {
            // 检查是否可以接受拖放
            if (e.Data.GetDataPresent(typeof(DesktopIcon)))
            {
                // 设置拖放效果为移动
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
                Debug.WriteLine("IconsPanel_DragOver: 接受拖放");
            }
            else
            {
                e.Effects = DragDropEffects.None;
                Debug.WriteLine("IconsPanel_DragOver: 拒绝拖放，数据类型不匹配");
                Debug.WriteLine($"可用格式: {string.Join(", ", e.Data.GetFormats())}");
            }
        }

        /// <summary>
        /// 处理图标面板的拖放事件
        /// </summary>
        private void IconsPanel_Drop(object sender, DragEventArgs e)
        {
            Debug.WriteLine("IconsPanel_Drop: 开始处理拖放");
            
            // 检查数据格式
            Debug.WriteLine($"可用格式: {string.Join(", ", e.Data.GetFormats())}");
            
            DesktopIcon icon = null;
            
            // 统一使用类型格式获取图标数据
            if (e.Data.GetDataPresent(typeof(DesktopIcon)))
            {
                icon = e.Data.GetData(typeof(DesktopIcon)) as DesktopIcon;
                Debug.WriteLine("IconsPanel_Drop: 从 typeof(DesktopIcon) 格式获取数据");
            }
            else if (e.Data.GetDataPresent(typeof(DesktopIcon)))
            {
                icon = e.Data.GetData(typeof(DesktopIcon)) as DesktopIcon;
                Debug.WriteLine("IconsPanel_Drop: 从 typeof(DesktopIcon) 格式获取数据");
            }
            
            if (icon != null && sender is ItemsControl itemsControl && itemsControl.Tag is IconGroup targetGroup)
            {
                Debug.WriteLine($"IconsPanel_Drop: 拖放图标 '{icon.Name}' 到分组 '{targetGroup.Name}'");
                
                try
                {
                    // 查找图标所属的分组
                    IconGroup sourceGroup = null;
                    bool isSystemIcon = false;
                    
                    // 先检查系统分组
                    foreach (var group in SystemGroups)
                    {
                        if (group.Icons.Contains(icon))
                        {
                            sourceGroup = group;
                            isSystemIcon = true;
                            Debug.WriteLine($"IconsPanel_Drop: 图标来自系统分组 '{group.Name}'");
                            break;
                        }
                    }
                    
                    // 如果不在系统分组中，检查自定义分组
                    if (sourceGroup == null)
                    {
                        foreach (var group in CustomGroups)
                        {
                            if (group.Icons.Contains(icon))
                            {
                                sourceGroup = group;
                                Debug.WriteLine($"IconsPanel_Drop: 图标来自自定义分组 '{group.Name}'");
                                break;
                            }
                        }
                    }
                    
                    // 如果找到了源分组
                    if (sourceGroup != null)
                    {
                        // 检查目标分组是否为系统分组
                        bool isTargetSystemGroup = SystemGroups.Contains(targetGroup);
                        
                        // 如果目标是系统分组，不允许拖入
                        if (isTargetSystemGroup)
                        {
                            Debug.WriteLine("IconsPanel_Drop: 不能将图标拖入系统分组");
                            MessageBox.Show("不能将图标拖入系统分组", "操作限制", MessageBoxButton.OK, MessageBoxImage.Information);
                            return;
                        }
                        
                        // 如果是同一个分组内的拖放，执行排序操作
                        if (sourceGroup == targetGroup)
                        {
                            Debug.WriteLine("IconsPanel_Drop: 同一分组内拖放，执行排序");
                            
                            // 获取拖放位置信息
                            Point dropPosition = e.GetPosition(itemsControl);
                            
                            // 查找目标位置的图标
                            DesktopIcon targetIcon = null;
                            int targetIndex = -1;
                            
                            // 遍历ItemsControl中的所有图标，找到最接近拖放位置的图标
                            for (int i = 0; i < itemsControl.Items.Count; i++)
                            {
                                var container = itemsControl.ItemContainerGenerator.ContainerFromIndex(i);
                                if (container is FrameworkElement element)
                                {
                                    var elementBounds = new Rect(element.TranslatePoint(new Point(0, 0), itemsControl), element.RenderSize);
                                    
                                    // 如果拖放位置在这个元素范围内
                                    if (elementBounds.Contains(dropPosition))
                                    {
                                        targetIcon = itemsControl.Items[i] as DesktopIcon;
                                        targetIndex = i;
                                        break;
                                    }
                                }
                            }
                            
                            // 如果找到了目标位置且不是拖拽的同一个图标
                            if (targetIcon != null && targetIcon != icon)
                            {
                                Debug.WriteLine($"IconsPanel_Drop: 将图标 '{icon.Name}' 移动到 '{targetIcon.Name}' 的位置");
                                
                                // 获取源图标的当前索引
                                int sourceIndex = targetGroup.Icons.IndexOf(icon);
                                
                                if (sourceIndex != -1 && sourceIndex != targetIndex)
                                {
                                    // 移除源图标
                                    targetGroup.Icons.RemoveAt(sourceIndex);
                                    
                                    // 调整目标索引（如果源索引在目标索引之前）
                                    if (sourceIndex < targetIndex)
                                    {
                                        targetIndex--;
                                    }
                                    
                                    // 插入到新位置
                                    targetGroup.Icons.Insert(targetIndex, icon);
                                    
                                    // 保存数据
                                    SaveData();
                                    Debug.WriteLine("IconsPanel_Drop: 同一分组内排序完成并保存");
                                }
                            }
                            else
                            {
                                Debug.WriteLine("IconsPanel_Drop: 未找到有效的目标位置或目标是同一图标");
                            }
                            
                            return;
                        }
                        // 如果是不同分组之间的拖放
                        else
                        {
                            // 如果是系统图标拖到自定义分组，执行复制操作
                            if (isSystemIcon)
                            {
                                Debug.WriteLine("IconsPanel_Drop: 系统图标拖到自定义分组，执行复制");
                                
                                // 检查目标分组中是否已存在相同路径的图标
                                if (targetGroup.Icons.Any(i => string.Equals(i.Path, icon.Path, StringComparison.OrdinalIgnoreCase)))
                                {
                                    Debug.WriteLine("IconsPanel_Drop: 目标分组已存在相同路径的图标");
                                    MessageBox.Show($"图标 \"{icon.Name}\" 已存在于目标分组中", "重复图标", MessageBoxButton.OK, MessageBoxImage.Information);
                                    return;
                                }
                                
                                // 创建图标的副本
                                var iconCopy = new DesktopIcon
                                {
                                    Name = icon.Name,
                                    Path = icon.Path,
                                    Group = targetGroup.Name,
                                    IconPath = icon.IconPath,
                                    Icon = icon.Icon,
                                    IsVisible = icon.IsVisible,
                                    X = icon.X,
                                    Y = icon.Y,
                                    LastModified = DateTime.Now
                                };
                                
                                // 添加到目标分组
                                targetGroup.Icons.Add(iconCopy);
                                Debug.WriteLine("IconsPanel_Drop: 已添加图标副本到目标分组");
                            }
                            // 如果是自定义分组的图标拖到其他自定义分组，执行移动操作
                            else
                            {
                                Debug.WriteLine("IconsPanel_Drop: 自定义分组图标拖到其他自定义分组，执行移动");
                                
                                // 检查目标分组中是否已存在相同路径的图标
                                if (targetGroup.Icons.Any(i => string.Equals(i.Path, icon.Path, StringComparison.OrdinalIgnoreCase)))
                                {
                                    Debug.WriteLine("IconsPanel_Drop: 目标分组已存在相同路径的图标");
                                    MessageBox.Show($"图标 \"{icon.Name}\" 已存在于目标分组中", "重复图标", MessageBoxButton.OK, MessageBoxImage.Information);
                                    return;
                                }
                                
                                // 从源分组中移除图标
                                sourceGroup.Icons.Remove(icon);
                                Debug.WriteLine("IconsPanel_Drop: 已从源分组移除图标");
                                
                                // 添加到目标分组
                                targetGroup.Icons.Add(icon);
                                Debug.WriteLine("IconsPanel_Drop: 已添加图标到目标分组");
                            }
                            
                            // 保存数据
                            SaveData();
                            Debug.WriteLine("IconsPanel_Drop: 已保存数据");
                            
                            // 标记事件已处理
                            e.Handled = true;
                        }
                    }
                    else
                    {
                        Debug.WriteLine("IconsPanel_Drop: 无法找到图标所属的分组");
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"拖放操作出错: {ex.Message}\n{ex.StackTrace}");
                    MessageBox.Show($"拖放操作出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                Debug.WriteLine("IconsPanel_Drop: 无效的拖放数据或目标");
            }
        }

        /// <summary>
        /// 处理滚动视图的拖动预览事件，用于自动滚动
        /// </summary>
        private void ScrollViewer_PreviewDragOver(object sender, DragEventArgs e)
        {
            if (sender is ScrollViewer scrollViewer)
            {
                const double autoScrollMargin = 30;
                const double autoScrollSpeed = 10;
                
                Point position = e.GetPosition(scrollViewer);
                
                // 如果鼠标在滚动视图的上部或下部边缘，启动自动滚动
                if (position.Y < autoScrollMargin)
                {
                    // 向上滚动
                    StartAutoScroll(scrollViewer, -autoScrollSpeed);
                }
                else if (position.Y > scrollViewer.ActualHeight - autoScrollMargin)
                {
                    // 向下滚动
                    StartAutoScroll(scrollViewer, autoScrollSpeed);
                }
                else
                {
                    // 停止自动滚动
                    StopAutoScroll();
                }
            }
        }

        /// <summary>
        /// 启动自动滚动
        /// </summary>
        private void StartAutoScroll(ScrollViewer scrollViewer, double scrollAmount)
        {
            // 如果已经在滚动，并且是同一个滚动视图和相同的滚动量，则不需要重新启动
            if (_autoScrollTimer != null && _currentScrollViewer == scrollViewer && _scrollAmount == scrollAmount)
            {
                return;
            }
            
            // 停止当前的自动滚动（如果有）
            StopAutoScroll();
            
            // 保存滚动视图和滚动量
            _currentScrollViewer = scrollViewer;
            _scrollAmount = scrollAmount;
            
            // 创建并启动定时器
            _autoScrollTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            
            _autoScrollTimer.Tick += (s, e) =>
            {
                if (_currentScrollViewer != null)
                {
                    // 执行滚动
                    _currentScrollViewer.ScrollToVerticalOffset(_currentScrollViewer.VerticalOffset + _scrollAmount);
                }
            };
            
            _autoScrollTimer.Start();
        }

        /// <summary>
        /// 停止自动滚动
        /// </summary>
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
    }
}
