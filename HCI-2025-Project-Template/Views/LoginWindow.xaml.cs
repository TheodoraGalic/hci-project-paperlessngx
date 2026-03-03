using HCI_2025_Project_Template.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace HCI_2025_Project_Template.Views;

/// <summary>
/// Interaction logic for LoginView.xaml
/// </summary>
public partial class LoginWindow : Window
{
    public LoginWindow(LoginViewModel loginViewModel)
    {
        InitializeComponent();
        DataContext = loginViewModel;
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel vm)
        {
            vm.Password = PasswordBox.Password;
        }
    }

}
