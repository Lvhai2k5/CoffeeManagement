using CoffeeApp.Data;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;

namespace CoffeeApp.ViewModels
{
    public class LoginViewModel : ViewModelBase
    {
        private readonly MainViewModel _mainViewModel;
        private string _username = "";
        private string _password = "";
        private string _errorMessage = "";
        private bool _isLoading;

        public string Username
        {
            get => _username;
            set => SetProperty(ref _username, value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public RelayCommand LoginCommand { get; }

        public LoginViewModel(MainViewModel mainViewModel)
        {
            _mainViewModel = mainViewModel;
            LoginCommand = new RelayCommand(ExecuteLogin);
        }

        private void ExecuteLogin()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Please enter both username and password.";
                return;
            }

            IsLoading = true;
            ErrorMessage = "";

            try
            {
                using (var db = new CoffeeDbContext())
                {
                    // Clean and standard check. Include Role so we know where to navigate.
                    var account = db.Accounts
                        .Include(a => a.Role)
                        .FirstOrDefault(a => a.Username == Username && a.PasswordHash == Password);

                    if (account != null)
                    {
                        if (account.Role?.RoleName == "Admin")
                        {
                            _mainViewModel.NavigateToAdmin(account);
                        }
                        else if (account.Role?.RoleName == "Cashier")
                        {
                            _mainViewModel.NavigateToPOS(account);
                        }
                        else if (account.Role?.RoleName == "Kitchen")
                        {
                            _mainViewModel.NavigateToKDS(account);
                        }
                        else
                        {
                            ErrorMessage = "Role not supported.";
                        }
                    }
                    else
                    {
                        ErrorMessage = "Invalid username or password.";
                    }
                }
            }
            catch (System.Exception ex)
            {
                ErrorMessage = $"Database error: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
