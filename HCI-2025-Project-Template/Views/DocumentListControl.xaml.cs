using HCI_2025_Project_Template.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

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
            DataContext = new DocumentListViewModel(new Services.DocumentListService());
        }
    }
}
