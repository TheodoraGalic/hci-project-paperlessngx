using HCI_2025_Project_Template.ViewModels;
using System.Windows.Controls;

namespace HCI_2025_Project_Template.Views
{
    /// <summary>
    /// Interaction logic for SettingsControl.xaml
    /// </summary>
    public partial class SettingsControl : UserControl
    {
        public SettingsControl()
        {
            InitializeComponent();
            DataContext = new SettingsViewModel();
        }
    }
}
