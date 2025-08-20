# 桌面管理器 (Desktop Manager)

一个基于WPF的桌面图标管理器，支持图标分组、折叠展开等功能。

### 绘制可折叠的区域
- 使用 `GroupBox` 控件创建分组区域
- 实现鼠标拖拽事件处理
- 支持折叠/展开动画效果

### 手动或自动导入桌面图标
- 扫描桌面文件夹获取所有图标
- 按文件类型自动分组
- 提取文件关联图标

### 记录分组关系并保存
- 使用JSON格式保存布局数据
- 支持分组位置、展开状态等
- 数据存储在用户AppData目录

### 支持点击打开文件
- 使用 `Process.Start` 打开文件
- 支持文件和文件夹
- 错误处理和用户提示

## 技术栈

- **.NET 6.0**: 跨平台开发框架
- **WPF**: 用户界面框架
- **Newtonsoft.Json**: JSON数据序列化
- **System.Drawing**: 图标处理
- **Windows API**: 窗口样式设置

## 使用方法

### 编译运行
```bash
dotnet build
dotnet run
```

## 配置说明

### 数据存储位置
```
%APPDATA%\DesktopManager\data.json
```

## 许可证

MIT License

## 贡献

欢迎提交Issue和Pull Request来改进这个项目！ 