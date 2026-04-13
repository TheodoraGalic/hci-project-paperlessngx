using HCI_2025_Project_Template.ViewModels;

using System.Windows.Controls;

namespace HCI_2025_Project_Template.Views
{
    /// <summary>
    /// Interaction logic for DocumentListControl.xaml
    /// </summary>
    public partial class DocumentListControl : UserControl
    {
        public DocumentListControl()
        {
            InitializeComponent();
            DataContext = new DocumentListViewModel(new Services.DocumentListService(), new Services.DocumentTypesService(), new Services.TagService());
        }
    }
}
