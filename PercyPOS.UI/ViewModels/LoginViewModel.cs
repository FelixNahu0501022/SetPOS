using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using PercyPOS.Core.Data;
using PercyPOS.Core.Repositories;
using PercyPOS.UI.Views;

namespace PercyPOS.UI.ViewModels
{
    public class LoginViewModel : INotifyPropertyChanged
    {
        private readonly UsuarioRepository _usuarioRepo;
        private readonly DatabaseConnection _db;
        private string _username = string.Empty;
        private string _password = string.Empty;

        public string Username
        {
            get => _username;
            set { _username = value; OnPropertyChanged(); }
        }

        public string Password
        {
            get => _password;
            set { _password = value; OnPropertyChanged(); }
        }

        public ICommand LoginCommand { get; }

        public LoginViewModel(UsuarioRepository usuarioRepo, DatabaseConnection db)
        {
            _usuarioRepo = usuarioRepo;
            _db = db;
            LoginCommand = new RelayCommand(async _ => await EjecutarLogin());
        }

        private async System.Threading.Tasks.Task EjecutarLogin()
        {
            if (string.IsNullOrEmpty(Username) || string.IsNullOrEmpty(Password))
            {
                MessageBox.Show("Por favor, ingrese sus credenciales.");
                return;
            }

            try
            {
                var usuario = await _usuarioRepo.ValidarUsuarioAsync(Username, Password);

                if (usuario != null)
                {
                    if (usuario.SucursalId.HasValue)
                    {
                        // RESTAURADO: Ruta correcta para el Cajero hacia la Terminal de Ventas
                        var productoRepo = new ProductoRepository(_db);
                        var ventaRepo = new VentaRepository(_db);
                        Guid turnoCajaPrueba = Guid.Parse("11111111-1111-1111-1111-111111111111");

                        var ventasVM = new VentasViewModel(ventaRepo, productoRepo, usuario.SucursalId.Value, usuario.Id, turnoCajaPrueba);
                        var ventasView = new VentasView { DataContext = ventasVM };

                        ventasView.Show();

                        foreach (Window window in Application.Current.Windows)
                        {
                            if (window is LoginView) { window.Close(); break; }
                        }
                    }
                    else
                    {
                        // Ruta para el Administrador Global
                        var adminVM = new AdminPanelViewModel(_db, usuario.Id);
                        var adminView = new AdminPanelView { DataContext = adminVM };

                        adminView.Show();

                        foreach (Window window in Application.Current.Windows)
                        {
                            if (window is LoginView) { window.Close(); break; }
                        }
                    }
                }
                else
                {
                    MessageBox.Show("Usuario o contraseña incorrectos.");
                }
            }
            catch (Exception ex)
            {
                string mensajeError = $"Error crítico durante la ejecución:\n{ex.Message}";
                if (ex.InnerException != null)
                {
                    mensajeError += $"\n\nDetalle técnico profundo:\n{ex.InnerException.Message}";
                }
                MessageBox.Show(mensajeError, "Fallo del Sistema", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}