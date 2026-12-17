using HCI_2025_Project_Template.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using HCI_2025_Project_Template.Views;

using System.Windows;
using HCI_2025_Project_Template.Services;

namespace HCI_2025_Project_Template;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public static ServiceProvider Services { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        LocalizationService.Initialize();
        //servisi
        Services = ServiceConfigurator.Configure();

        var apiClient = new ApiClient();
        var storage = new CredentialStorageService();
        var savedToken = storage.LoadToken();
        if (!string.IsNullOrEmpty(savedToken))
        {
            SessionManager.SetToken(savedToken);
            apiClient.SetAuthToken(savedToken);

            new MainWindow().Show();
            //var loginWindow = Services.GetRequiredService<LoginWindow>();
            //loginWindow.Show();
        }
        else
        {
            var loginWindow = Services.GetRequiredService<LoginWindow>();
            loginWindow.Show();
        }
    }
}
