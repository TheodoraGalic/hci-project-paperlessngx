using HCI_2025_Project_Template.ViewModels;
using System.Windows;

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

    private void PasswordHidden_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel vm)
        {
            vm.Password = PasswordHidden.Password;
        }
    }

    private void PasswordVisible_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel vm)
        {
            vm.Password = PasswordVisible.Text;
        }
    }

    private void Username_UsernameChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel vm)
        {
            vm.Username = Username.Text;
        }
    }

    private void TogglePassword(object sender, RoutedEventArgs e)
    {
        if (PasswordVisible.Visibility == Visibility.Collapsed)
        {
            PasswordVisible.Text = PasswordHidden.Password;
            PasswordHidden.Visibility = Visibility.Collapsed;
            PasswordVisible.Visibility = Visibility.Visible;
        }
        else
        {
            PasswordHidden.Password = PasswordVisible.Text;
            PasswordVisible.Visibility = Visibility.Collapsed;
            PasswordHidden.Visibility = Visibility.Visible;
        }
    }
}