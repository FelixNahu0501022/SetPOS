using System.Windows;
using System.Windows.Controls;
using PercyPOS.UI.ViewModels;

namespace PercyPOS.UI.Views
{
    public partial class LoginView : Window
    {
        public LoginView()
        {
            InitializeComponent();
        }

        // Este es el método que le falta a tu compilador (Error CS1061)
        private void TxtPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is LoginViewModel vm)
            {
                vm.Password = ((PasswordBox)sender).Password;
            }
        }
    }
}