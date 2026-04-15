using HCI_2025_Project_Template.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace HCI_2025_Project_Template.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowModel();

        // Automatski selektuj Documents pri pokretanju
        MenuList.SelectedIndex = 0;
    }
    
    private void MenuList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MenuList.SelectedItem is ListBoxItem item)
        {
            string page = item.Tag.ToString();

            switch (page)
            {
                 case "Documents":
                     PageTitle.Text = "Dokumenti";
                     MainContent.Content = new DocumentListControl();
                     break;
                
               case "Tagovi":
                   PageTitle.Text = "Tagovi";
                   MainContent.Content = new TagManagementControl();
                   break;

                case "Settings":
                    PageTitle.Text = "Settings";
                    MainContent.Content = new SettingsControl();
                    break;
            }
        }
    }
}
