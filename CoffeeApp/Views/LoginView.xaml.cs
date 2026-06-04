using CoffeeApp.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace CoffeeApp.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is LoginViewModel vm)
            {
                vm.Password = TxtPass.Password;
            }
        }
    }
}
