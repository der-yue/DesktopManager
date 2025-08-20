using System;
using System.Drawing;
using System.Text.Json.Serialization;

namespace DesktopManager.Models
{
    public class DesktopIcon
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public string Group { get; set; } = "默认分组";
        public double X { get; set; }
        public double Y { get; set; }
        public bool IsVisible { get; set; } = true;
        public DateTime LastModified { get; set; } = DateTime.Now;
        
        // 图标信息
        public string IconPath { get; set; } = "";
        
        [JsonIgnore]
        public Icon Icon { get; set; } = null!;
        
        public DesktopIcon() { }
        
        public DesktopIcon(string name, string path, string group = "默认分组")
        {
            Name = name;
            Path = path;
            Group = group;
        }
    }
}
