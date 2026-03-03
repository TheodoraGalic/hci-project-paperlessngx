using HCI_2025_Project_Template.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using HCI_2025_Project_Template.Views;

using System.Windows;

namespace HCI_2025_Project_Template
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static ServiceProvider Services { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            Services = ServiceConfigurator.Configure();

            var loginWindow = Services.GetRequiredService<LoginWindow>();
            loginWindow.Show();
        }
    }

}
