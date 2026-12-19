using System.Windows;
using System.Windows.Controls;
using MaterialDesignThemes.Wpf;

namespace HCI_2025_Project_Template.Views;

public partial class TagDeleteDialog : UserControl
{
    // Identifikator DialogHost-a u TagManagementControl.xaml
    public const string DialogIdentifier = "TagDialogHost";

    public TagDeleteDialog(string title, string message)
    {
        InitializeComponent();
        TitleText.Text = title;
        MessageText.Text = message;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogHost.Close(DialogIdentifier, false);
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        DialogHost.Close(DialogIdentifier, true);
    }
}
