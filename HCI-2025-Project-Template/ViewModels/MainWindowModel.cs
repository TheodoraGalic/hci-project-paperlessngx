using HCI_2025_Project_Template.Commands;
using HCI_2025_Project_Template.Themes;
using System.Windows.Input;
namespace HCI_2025_Project_Template.ViewModels;

public class MainWindowModel : BaseViewModel
{
    public ICommand ChangeMenuExpansion { get; }
    private bool _isMenuExpanded = true;
    private double _drawerWidth = 120;

    public MainWindowModel()
    {
        ChangeMenuExpansion = new AsyncRelayCommand(ChangeMenu, CanExpand);
        ThemeService.InitializeTheme();
    }

    private bool CanExpand() { return true; }

    private async Task ChangeMenu()
    {
        IsMenuExpanded = !IsMenuExpanded;
    }

    public bool IsMenuExpanded
    {
        get => _isMenuExpanded;
        set
        {
            _isMenuExpanded = value;
            DrawerWidth = value ? 120 : 40; // 40 = ikonica (24) + po 8 px razmaka sa obje strane
            OnPropertyChanged(nameof(IsMenuExpanded));
        }
    }

    public double DrawerWidth
    {
        get => _drawerWidth;
        set { _drawerWidth = value; 
            OnPropertyChanged(nameof(DrawerWidth)); }
    }
}