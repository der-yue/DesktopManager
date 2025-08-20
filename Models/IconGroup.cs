using System.Collections.ObjectModel;
using System.ComponentModel;

namespace DesktopManager.Models
{
    public class IconGroup : INotifyPropertyChanged
    {
        private string _name = "";
        private bool _isExpanded = true;
        private bool _isVisible = true;
        
        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                OnPropertyChanged(nameof(Name));
            }
        }
        
        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                _isExpanded = value;
                OnPropertyChanged(nameof(IsExpanded));
            }
        }
        
        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                _isVisible = value;
                OnPropertyChanged(nameof(IsVisible));
            }
        }
        
        
        public ObservableCollection<DesktopIcon> Icons { get; set; } = new();
        
        public IconGroup(string name)
        {
            Name = name;
        }
        
        public event PropertyChangedEventHandler PropertyChanged;
        
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
} 