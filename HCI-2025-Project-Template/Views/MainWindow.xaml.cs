using HCI_2025_Project_Template.Themes;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace HCI_2025_Project_Template.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        ThemeService.InitializeTheme();
    }

    public void Menu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            switch (btn.Name)
            {
                //case "BtnDokumenti":
                //    MainContent.Content = new DokumentiControl(); // UserControl za dokumente
                //    break;
                case "BtnSettings":
                    MainContent.Content = new SettingsControl(); // UserControl za settings
                    break;
               // case "BtnTagovi":
               //     MainContent.Content = new TagoviControl(); // UserControl za tagove
               //     break;
            }
        }
    }
}
