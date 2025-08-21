using System.Windows;
using System.Windows.Controls;

namespace DesktopManager
{
    /// <summary>
    /// 输入对话框，用于获取用户输入的文本
    /// </summary>
    public class InputDialog : Window
    {
        private TextBox _textBox;
        
        /// <summary>
        /// 用户输入的文本
        /// </summary>
        public string InputText { get; private set; }
        
        /// <summary>
        /// 创建一个新的输入对话框
        /// </summary>
        /// <param name="title">对话框标题</param>
        /// <param name="prompt">提示文本</param>
        /// <param name="defaultText">默认文本</param>
        public InputDialog(string title, string prompt, string defaultText = "")
        {
            Title = title;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            SizeToContent = SizeToContent.WidthAndHeight;
            Width = 300;
            ResizeMode = ResizeMode.NoResize;
            WindowStyle = WindowStyle.ToolWindow;
            
            var grid = new Grid { Margin = new Thickness(10) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            
            // 提示文本
            var promptTextBlock = new TextBlock
            {
                Text = prompt,
                Margin = new Thickness(0, 0, 0, 5)
            };
            Grid.SetRow(promptTextBlock, 0);
            grid.Children.Add(promptTextBlock);
            
            // 输入框
            _textBox = new TextBox
            {
                Text = defaultText,
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(_textBox, 1);
            grid.Children.Add(_textBox);
            
            // 按钮面板
            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetRow(buttonPanel, 2);
            
            // 确定按钮
            var okButton = new Button
            {
                Content = "确定",
                IsDefault = true,
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(0, 0, 5, 0)
            };
            okButton.Click += (s, e) =>
            {
                InputText = _textBox.Text;
                DialogResult = true;
            };
            buttonPanel.Children.Add(okButton);
            
            // 取消按钮
            var cancelButton = new Button
            {
                Content = "取消",
                IsCancel = true,
                Padding = new Thickness(10, 5, 10, 5)
            };
            cancelButton.Click += (s, e) => DialogResult = false;
            buttonPanel.Children.Add(cancelButton);
            
            grid.Children.Add(buttonPanel);
            
            Content = grid;
            
            // 加载后聚焦到输入框
            Loaded += (s, e) =>
            {
                _textBox.Focus();
                _textBox.SelectAll();
            };
        }
    }
}