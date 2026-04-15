using HCI_2025_Project_Template.ViewModels;
using System.Windows.Controls;

namespace HCI_2025_Project_Template.Views;

    /// <summary>
    /// Interaction logic for TagManagementControl.xaml
    /// </summary>
    public partial class TagManagementControl : UserControl
    {
        public TagManagementControl()
        {
            InitializeComponent();
        DataContext = new TagManagementViewModel(new Services.TagService());
    }
    }
