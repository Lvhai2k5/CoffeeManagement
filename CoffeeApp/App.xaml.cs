using System;
using System.Windows;
using CoffeeApp.Data;
using CoffeeApp.Services;

namespace CoffeeApp
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                // Initialize database and seed default values
                using (var db = new CoffeeDbContext())
                {
                    db.SeedInitialData();
                }

                // Start Self-Hosted SignalR Hub
                SignalRServerHost.StartServer();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Initialization error: {ex.Message}\nPlease make sure SQL Server LocalDB is running.", "Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            try
            {
                await SignalRServerHost.StopServer();
            }
            catch { }

            base.OnExit(e);
        }
    }
}
