using HCI_2025_Project_Template.Views;
using System.Windows.Input;
using System.Windows;
using HCI_2025_Project_Template.Services;
using HCI_2025_Project_Template.Commands;

namespace HCI_2025_Project_Template.ViewModels;

public class LoginViewModel : BaseViewModel
{
    private readonly AuthService _authService;

    private string _username;
    private string _password;

    public ICommand LoginCommand { get; }

    public LoginViewModel()
    {
        _authService = new AuthService(new ApiClient());
        LoginCommand = new AsyncRelayCommand(async () => await Login(), CanLogin);
    }

    private bool CanLogin()
    {
        return !string.IsNullOrWhiteSpace(Username)
            && !string.IsNullOrWhiteSpace(Password);
    }

    private async Task Login()
    {
        var result = await _authService.LoginAsync(Username, Password);

        if (result != null)
        {
            MessageBox.Show("Login uspješan!");

            SessionManager.SetToken(result.Token); // Sačuvati token

            var main = new MainWindow();
            main.Show();

            Application.Current.Windows[0].Close();
        }
        else
        {
            MessageBox.Show("Neispravni podaci.");
        }
    }

    public string Username
    {
        get => _username;
        set
        {
            _username = value;
            OnPropertyChanged();
            //TODO dodati provjera...  // if(!string.IsNullOrWhiteSpace(_username) || !string.IsNullOrEmpty(_username))
            ((AsyncRelayCommand)LoginCommand).RaiseCanExecuteChanged();
        }
    }

    public string Password
    {
        get => _password;
        set
        {
            _password = value;
            OnPropertyChanged();
            //TODO
            if (!string.IsNullOrWhiteSpace(_password) || !string.IsNullOrEmpty(_password))
                ((AsyncRelayCommand)LoginCommand).RaiseCanExecuteChanged();
        }
    }
}