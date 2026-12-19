using HCI_2025_Project_Template.Views;
using System.Windows.Input;
using System.Windows;
using HCI_2025_Project_Template.Services;
using HCI_2025_Project_Template.Commands;
using HCI_2025_Project_Template.Models;
using HCI_2025_Project_Template.Themes;

namespace HCI_2025_Project_Template.ViewModels;

public class LoginViewModel : BaseViewModel
{
    private string _username;
    private string _password;
    private bool _rememberMe;
    private bool _isLoading;
    private readonly AuthService _authService;
    private CredentialStorageService _credentialStorageService;
    private ApiClient _apiClient;
    public ICommand LoginCommand { get; }

    public LoginViewModel(AuthService authService, CredentialStorageService credentialStorageService, ApiClient apiClient)
    {
        _authService = authService; 
        _credentialStorageService = credentialStorageService;    
        _apiClient = apiClient;     
        LoginCommand = new AsyncRelayCommand( Login, CanLogin);
        ThemeService.InitializeTheme();
    }

    private bool CanLogin()
    {
        return !string.IsNullOrWhiteSpace(Username)
            && !string.IsNullOrWhiteSpace(Password)
            && !IsLoading;  // dugme onemogućeno dok spinner radi
    }

    private async Task Login()
    {
        try
        {
            IsLoading = true;  // PRIKAŽI spinner
            var result = await _authService.LoginAsync(Username, Password);
        if (result != null)
        {
            SaveToken(result);

            var main = new MainWindow();
            main.Show();
            Application.Current.Windows[0].Close();
        }
        else
        {
            MessageBox.Show(LocalizationService.Get("Str_Login_InvalidData"));
        }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, LocalizationService.Get("Str_Login_ErrorTitle"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false; // SKRIJ spinner
        }
    }

    public void SaveToken(LoginResponse? response)
    {
        if (response?.Token != null)
        {
            SessionManager.SetToken(response.Token);
            _apiClient.SetAuthToken(response.Token);    //da token doda u header svakog request-a

            if (RememberMe)
            {
                _credentialStorageService.SetRememberMe(RememberMe);
                _credentialStorageService.SaveToken(response.Token);    //cuva lokalno
            }
            else
            {
                // Bez "Zapamti me" token se ne čuva, pa pri sljedećem pokretanju treba prijava
                _credentialStorageService.ClearToken();
            }
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            _isLoading = value;
            OnPropertyChanged();
            ((AsyncRelayCommand)LoginCommand).RaiseCanExecuteChanged(); // dugme Login zavisi od IsLoading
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
                ((AsyncRelayCommand)LoginCommand).RaiseCanExecuteChanged();
        }
    }

    public bool RememberMe
    {
        get => _rememberMe;
        set
        {
            _rememberMe = value;
            _credentialStorageService.SetRememberMe(_rememberMe);
        }
    }
}