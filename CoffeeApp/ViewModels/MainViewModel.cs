using CoffeeApp.Services;
using CoffeeApp.Models;
using System.Threading.Tasks;
using System.Windows;

namespace CoffeeApp.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private ViewModelBase? _currentViewModel;
        private bool _isSignalRConnected = true;
        private string _connectionStatusText = "Connected";
        private string _currentUserFullName = "";
        private string _currentUserRole = "";
        private Account? _currentAccount;

        public static SignalRClientService SignalRClient { get; } = new SignalRClientService();

        public ViewModelBase? CurrentViewModel
        {
            get => _currentViewModel;
            set => SetProperty(ref _currentViewModel, value);
        }

        public bool IsSignalRConnected
        {
            get => _isSignalRConnected;
            set
            {
                if (SetProperty(ref _isSignalRConnected, value))
                {
                    ConnectionStatusText = value ? "Connected" : "Disconnected (Polling Mode)";
                }
            }
        }

        public string ConnectionStatusText
        {
            get => _connectionStatusText;
            set => SetProperty(ref _connectionStatusText, value);
        }

        public string CurrentUserFullName
        {
            get => _currentUserFullName;
            set => SetProperty(ref _currentUserFullName, value);
        }

        public string CurrentUserRole
        {
            get => _currentUserRole;
            set => SetProperty(ref _currentUserRole, value);
        }

        public Account? CurrentAccount
        {
            get => _currentAccount;
            set
            {
                if (SetProperty(ref _currentAccount, value))
                {
                    if (value != null)
                    {
                        CurrentUserFullName = value.FullName;
                        CurrentUserRole = value.Role?.RoleName ?? "Unknown";
                    }
                    else
                    {
                        CurrentUserFullName = "";
                        CurrentUserRole = "";
                    }
                }
            }
        }

        public MainViewModel()
        {
            // Set initial screen
            NavigateToLogin();

            // Connect client to Hub
            SignalRClient.OnConnectionStatusChanged += (connected) =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    IsSignalRConnected = connected;
                });
            };

            Task.Run(async () =>
            {
                await Task.Delay(1000); // Wait for Kestrel server initialization in App.xaml.cs
                await SignalRClient.InitializeAsync();
            });
        }

        public void NavigateToLogin()
        {
            CurrentViewModel = new LoginViewModel(this);
        }

        public void NavigateToPOS(Account account)
        {
            CurrentAccount = account;
            CurrentViewModel = new POSViewModel(this);
        }

        public void NavigateToKDS(Account account)
        {
            CurrentAccount = account;
            CurrentViewModel = new KDSViewModel(this);
        }

        public void NavigateToAdmin(Account account)
        {
            CurrentAccount = account;
            CurrentViewModel = new AdminViewModel(this);
        }
    }
}
