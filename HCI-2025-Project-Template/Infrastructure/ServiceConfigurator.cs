using HCI_2025_Project_Template.Services;
using HCI_2025_Project_Template.ViewModels;
using HCI_2025_Project_Template.Views;
using Microsoft.Extensions.DependencyInjection;

namespace HCI_2025_Project_Template.Infrastructure;

public static class ServiceConfigurator
{
    public static ServiceProvider Configure()
    {
        var services = new ServiceCollection();

        // services
        services.AddSingleton<ApiClient>();
        services.AddSingleton<AuthService>();
        //services.AddSingleton<CredentialStorageService>();

        // viewmodels
        services.AddTransient<LoginViewModel>();

        // views
        services.AddTransient<LoginWindow>();

        return services.BuildServiceProvider();
    }
}
