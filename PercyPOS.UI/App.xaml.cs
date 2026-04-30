using System.Windows;
using PercyPOS.Core.Data;
using PercyPOS.Core.Repositories;
using PercyPOS.UI.ViewModels;
using PercyPOS.UI.Views;

namespace PercyPOS.UI
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 1. Cadena de conexión con tus credenciales locales
            string connectionString = "Host=localhost;Port=5432;Database=Gusftoff;Username=postgres;Password=TaskForce141;";

            try
            {
                // 2. Inicializamos la infraestructura del Backend
                var dbConnection = new DatabaseConnection(connectionString);
                var usuarioRepo = new UsuarioRepository(dbConnection);

                // 3. Inyectamos 'dbConnection' en el ViewModel
                // Esto permite que el Login cree el repositorio del Catálogo al entrar con éxito.
                var loginViewModel = new LoginViewModel(usuarioRepo, dbConnection);

                // 4. Creamos la Vista de Login y vinculamos el ViewModel
                var loginView = new LoginView
                {
                    DataContext = loginViewModel
                };

                // 5. Establecemos la ventana principal del proceso
                // Esto evita conflictos de cierre cuando pasemos al siguiente módulo.
                this.MainWindow = loginView;
                loginView.Show();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Error crítico al iniciar el sistema:\n{ex.Message}",
                                "Fallo de Infraestructura",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);

                Current.Shutdown();
            }
        }
    }
}