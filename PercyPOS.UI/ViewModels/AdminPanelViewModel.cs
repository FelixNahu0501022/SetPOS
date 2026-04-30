using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using PercyPOS.Core.Data;
using PercyPOS.Core.Models;
using PercyPOS.Core.Repositories;
using PercyPOS.UI.Views;

namespace PercyPOS.UI.ViewModels
{
    public class AdminPanelViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseConnection _db;
        private readonly VentaRepository _ventaRepo;
        private readonly SucursalRepository _sucursalRepo;
        private readonly UsuarioRepository _usuarioRepo;
        private readonly RolRepository _rolRepo;
        private readonly CategoriaRepository _categoriaRepo;
        private readonly ProductoRepository _productoRepo;
        private readonly Guid _adminId;

        #region Navegación Maestro-Detalle
        private bool _isVistaPrincipalVisible = true;
        public bool IsVistaPrincipalVisible
        {
            get => _isVistaPrincipalVisible;
            set { _isVistaPrincipalVisible = value; OnPropertyChanged(); }
        }

        private bool _isVistaSucursalVisible = false;
        public bool IsVistaSucursalVisible
        {
            get => _isVistaSucursalVisible;
            set { _isVistaSucursalVisible = value; OnPropertyChanged(); }
        }

        private string _nombreSucursalActual = "Seleccione una Sucursal";
        public string NombreSucursalActual
        {
            get => _nombreSucursalActual;
            set { _nombreSucursalActual = value; OnPropertyChanged(); }
        }
        #endregion

        #region Sucursales (Catálogo Principal)
        public ObservableCollection<Sucursal> Sucursales { get; set; } = new();

        private Sucursal? _sucursalSeleccionada;
        public Sucursal? SucursalSeleccionada
        {
            get => _sucursalSeleccionada;
            set 
            { 
                _sucursalSeleccionada = value; 
                if (value != null)
                {
                    NombreSucursalEdicion = value.Nombre;
                    DireccionSucursalEdicion = value.Direccion;
                }
                OnPropertyChanged(); 
            }
        }

        private string _nombreSucursalEdicion = string.Empty;
        public string NombreSucursalEdicion { get => _nombreSucursalEdicion; set { _nombreSucursalEdicion = value; OnPropertyChanged(); } }

        private string _direccionSucursalEdicion = string.Empty;
        public string DireccionSucursalEdicion { get => _direccionSucursalEdicion; set { _direccionSucursalEdicion = value; OnPropertyChanged(); } }
        #endregion

        #region Usuarios (Global)
        public ObservableCollection<Usuario> Usuarios { get; set; } = new();
        public ObservableCollection<Rol> Roles { get; set; } = new();

        private Usuario? _usuarioSeleccionado;
        public Usuario? UsuarioSeleccionado
        {
            get => _usuarioSeleccionado;
            set 
            { 
                _usuarioSeleccionado = value; 
                if (value != null)
                {
                    UsernameEdicion = value.Username;
                    PasswordEdicion = "";
                    RolIdEdicion = value.RolId;
                    SucursalIdUsuarioEdicion = value.SucursalId;
                }
                OnPropertyChanged(); 
            }
        }

        private string _usernameEdicion = string.Empty;
        public string UsernameEdicion { get => _usernameEdicion; set { _usernameEdicion = value; OnPropertyChanged(); } }

        private string _passwordEdicion = string.Empty;
        public string PasswordEdicion { get => _passwordEdicion; set { _passwordEdicion = value; OnPropertyChanged(); } }

        private Guid _rolIdEdicion;
        public Guid RolIdEdicion { get => _rolIdEdicion; set { _rolIdEdicion = value; OnPropertyChanged(); } }

        private Guid? _sucursalIdUsuarioEdicion;
        public Guid? SucursalIdUsuarioEdicion { get => _sucursalIdUsuarioEdicion; set { _sucursalIdUsuarioEdicion = value; OnPropertyChanged(); } }
        #endregion

        #region Catálogo y Operaciones (Detalle por Sucursal)
        private Guid? _sucursalCatalogoSeleccionada;
        public Guid? SucursalCatalogoSeleccionada
        {
            get => _sucursalCatalogoSeleccionada;
            set { _sucursalCatalogoSeleccionada = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Categoria> Categorias { get; set; } = new();
        public ObservableCollection<Producto> Productos { get; set; } = new();
        public ObservableCollection<Orden> Ordenes { get; set; } = new();
        public ObservableCollection<TurnoCaja> Turnos { get; set; } = new();

        // Dashboard Local
        private decimal _totalVentas;
        public decimal TotalVentas { get => _totalVentas; set { _totalVentas = value; OnPropertyChanged(); } }

        private int _cantidadAnuladas;
        public int CantidadAnuladas { get => _cantidadAnuladas; set { _cantidadAnuladas = value; OnPropertyChanged(); } }

        private Orden? _ordenSeleccionada;
        public Orden? OrdenSeleccionada { get => _ordenSeleccionada; set { _ordenSeleccionada = value; OnPropertyChanged(); } }

        private TurnoCaja? _turnoSeleccionado;
        public TurnoCaja? TurnoSeleccionado { get => _turnoSeleccionado; set { _turnoSeleccionado = value; OnPropertyChanged(); } }

        // Campos Producto
        private Producto? _productoSeleccionado;
        public Producto? ProductoSeleccionado
        {
            get => _productoSeleccionado;
            set
            {
                _productoSeleccionado = value;
                if (value != null)
                {
                    NombreProductoEdicion = value.Nombre;
                    PrecioProductoEdicion = value.Precio.ToString("N2");
                    CategoriaIdEdicion = value.CategoriaId;
                }
                OnPropertyChanged();
            }
        }

        private string _nombreProductoEdicion = string.Empty;
        public string NombreProductoEdicion { get => _nombreProductoEdicion; set { _nombreProductoEdicion = value; OnPropertyChanged(); } }
        
        private string _precioProductoEdicion = string.Empty;
        public string PrecioProductoEdicion { get => _precioProductoEdicion; set { _precioProductoEdicion = value; OnPropertyChanged(); } }
        
        private Guid _categoriaIdEdicion;
        public Guid CategoriaIdEdicion { get => _categoriaIdEdicion; set { _categoriaIdEdicion = value; OnPropertyChanged(); } }

        // Campos Categoria
        private Categoria? _categoriaSeleccionada;
        public Categoria? CategoriaSeleccionada
        {
            get => _categoriaSeleccionada;
            set
            {
                _categoriaSeleccionada = value;
                if (value != null) NombreCategoriaEdicion = value.Nombre;
                OnPropertyChanged();
            }
        }
        private string _nombreCategoriaEdicion = string.Empty;
        public string NombreCategoriaEdicion { get => _nombreCategoriaEdicion; set { _nombreCategoriaEdicion = value; OnPropertyChanged(); } }

        #endregion

        #region Comandos
        public ICommand EntrarSucursalCommand { get; }
        public ICommand VolverPrincipalCommand { get; }
        public ICommand CerrarSesionCommand { get; }

        public ICommand GuardarSucursalCommand { get; }
        public ICommand LimpiarSucursalCommand { get; }
        public ICommand EliminarSucursalCommand { get; }

        public ICommand GuardarUsuarioCommand { get; }
        public ICommand LimpiarUsuarioCommand { get; }
        public ICommand EliminarUsuarioCommand { get; }

        public ICommand GuardarProductoCommand { get; }
        public ICommand LimpiarProductoCommand { get; }
        public ICommand GuardarCategoriaCommand { get; }
        public ICommand LimpiarCategoriaCommand { get; }

        public ICommand AnularOrdenCommand { get; }
        public ICommand CerrarTurnoCommand { get; }
        #endregion

        public AdminPanelViewModel(DatabaseConnection db, Guid adminId)
        {
            _db = db;
            _ventaRepo = new VentaRepository(db);
            _sucursalRepo = new SucursalRepository(db);
            _usuarioRepo = new UsuarioRepository(db);
            _rolRepo = new RolRepository(db);
            _categoriaRepo = new CategoriaRepository(db);
            _productoRepo = new ProductoRepository(db);
            _adminId = adminId;

            EntrarSucursalCommand = new RelayCommand(async param => await EntrarSucursal(param as Sucursal));
            VolverPrincipalCommand = new RelayCommand(_ => VolverPrincipal());
            CerrarSesionCommand = new RelayCommand(_ => CerrarSesion());

            GuardarSucursalCommand = new RelayCommand(async _ => await GuardarSucursal());
            LimpiarSucursalCommand = new RelayCommand(_ => LimpiarSucursal());
            EliminarSucursalCommand = new RelayCommand(async _ => await EliminarSucursal());

            GuardarUsuarioCommand = new RelayCommand(async _ => await GuardarUsuario());
            LimpiarUsuarioCommand = new RelayCommand(_ => LimpiarUsuario());
            EliminarUsuarioCommand = new RelayCommand(async _ => await EliminarUsuario());

            GuardarProductoCommand = new RelayCommand(async _ => await GuardarProducto());
            LimpiarProductoCommand = new RelayCommand(_ => LimpiarProducto());
            GuardarCategoriaCommand = new RelayCommand(async _ => await GuardarCategoria());
            LimpiarCategoriaCommand = new RelayCommand(_ => LimpiarCategoria());

            AnularOrdenCommand = new RelayCommand(async _ => await AnularOrden());
            CerrarTurnoCommand = new RelayCommand(async _ => await CerrarTurno());

            _ = CargarDatosPrincipalesAsync();
        }

        private async Task CargarDatosPrincipalesAsync()
        {
            var roles = await _rolRepo.ObtenerRolesAsync();
            Roles.Clear();
            foreach (var r in roles) Roles.Add(r);

            var sucursales = await _sucursalRepo.ObtenerSucursalesActivasAsync();
            Sucursales.Clear();
            foreach (var s in sucursales) Sucursales.Add(s);

            var usuarios = await _usuarioRepo.ObtenerUsuariosAsync();
            Usuarios.Clear();
            foreach (var u in usuarios) Usuarios.Add(u);
        }

        #region Navegación
        private async Task EntrarSucursal(Sucursal? sucursal)
        {
            if (sucursal == null) return;
            
            SucursalCatalogoSeleccionada = sucursal.Id;
            NombreSucursalActual = sucursal.Nombre;
            
            await CargarDatosSucursalInternosAsync(sucursal.Id);

            IsVistaPrincipalVisible = false;
            IsVistaSucursalVisible = true;
        }

        private void VolverPrincipal()
        {
            IsVistaSucursalVisible = false;
            IsVistaPrincipalVisible = true;
            SucursalCatalogoSeleccionada = null;
            NombreSucursalActual = "Seleccione una Sucursal";
        }

        private async Task CargarDatosSucursalInternosAsync(Guid sucursalId)
        {
            // Catálogo
            var cats = await _categoriaRepo.ObtenerPorSucursalAsync(sucursalId);
            Categorias.Clear();
            foreach (var c in cats) Categorias.Add(c);

            var prods = await _productoRepo.ObtenerPorSucursalAsync(sucursalId);
            Productos.Clear();
            foreach (var p in prods) Productos.Add(p);

            LimpiarProducto();
            LimpiarCategoria();

            // Auditoría y Ventas
            var ordenes = await _ventaRepo.ObtenerOrdenesPorSucursalAsync(sucursalId);
            Ordenes.Clear();
            foreach (var o in ordenes) Ordenes.Add(o);

            var turnos = await _ventaRepo.ObtenerTurnosPorSucursalAsync(sucursalId);
            Turnos.Clear();
            foreach (var t in turnos) Turnos.Add(t);

            TotalVentas = Ordenes.Where(o => o.Estado == "Pagado").Sum(o => o.Total);
            CantidadAnuladas = Ordenes.Count(o => o.Estado == "Anulado");
        }
        #endregion

        #region Sucursales
        private async Task GuardarSucursal()
        {
            if (string.IsNullOrWhiteSpace(NombreSucursalEdicion)) return;
            if (SucursalSeleccionada == null)
                await _sucursalRepo.CrearSucursalAsync(new Sucursal { Id = Guid.NewGuid(), Nombre = NombreSucursalEdicion, Direccion = DireccionSucursalEdicion, Activo = true });
            else
            {
                SucursalSeleccionada.Nombre = NombreSucursalEdicion;
                SucursalSeleccionada.Direccion = DireccionSucursalEdicion;
                await _sucursalRepo.ActualizarSucursalAsync(SucursalSeleccionada);
            }
            await CargarDatosPrincipalesAsync();
            LimpiarSucursal();
            MessageBox.Show("Sucursal guardada exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        private void LimpiarSucursal() { SucursalSeleccionada = null; NombreSucursalEdicion = string.Empty; DireccionSucursalEdicion = string.Empty; }
        private async Task EliminarSucursal()
        {
            if (SucursalSeleccionada == null) return;
            if (MessageBox.Show("¿Eliminar sucursal?", "Confirmar", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    await _sucursalRepo.EliminarSucursalAsync(SucursalSeleccionada.Id);
                    await CargarDatosPrincipalesAsync();
                    LimpiarSucursal();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Error de Validación", MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
        }
        #endregion

        #region Usuarios
        private async Task GuardarUsuario()
        {
            if (string.IsNullOrWhiteSpace(UsernameEdicion) || RolIdEdicion == Guid.Empty) { MessageBox.Show("Usuario y Rol son obligatorios."); return; }
            if (UsuarioSeleccionado == null)
            {
                if (string.IsNullOrWhiteSpace(PasswordEdicion)) { MessageBox.Show("Contraseña obligatoria."); return; }
                await _usuarioRepo.CrearUsuarioAsync(new Usuario { Id = Guid.NewGuid(), Username = UsernameEdicion, PasswordHash = PasswordEdicion, RolId = RolIdEdicion, SucursalId = SucursalIdUsuarioEdicion, Activo = true });
            }
            else
            {
                UsuarioSeleccionado.Username = UsernameEdicion;
                UsuarioSeleccionado.RolId = RolIdEdicion;
                UsuarioSeleccionado.SucursalId = SucursalIdUsuarioEdicion;
                if (!string.IsNullOrWhiteSpace(PasswordEdicion)) UsuarioSeleccionado.PasswordHash = PasswordEdicion;
                await _usuarioRepo.ActualizarUsuarioAsync(UsuarioSeleccionado);
            }
            await CargarDatosPrincipalesAsync();
            LimpiarUsuario();
            MessageBox.Show("Usuario guardado exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        private void LimpiarUsuario() { UsuarioSeleccionado = null; UsernameEdicion = ""; PasswordEdicion = ""; RolIdEdicion = Guid.Empty; SucursalIdUsuarioEdicion = null; }
        private async Task EliminarUsuario()
        {
            if (UsuarioSeleccionado == null) return;
            if (MessageBox.Show("¿Eliminar usuario?", "Confirmar", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    await _usuarioRepo.EliminarUsuarioAsync(UsuarioSeleccionado.Id);
                    await CargarDatosPrincipalesAsync();
                    LimpiarUsuario();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Error de Validación", MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
        }
        #endregion

        #region Catálogo Sucursal
        private async Task GuardarProducto()
        {
            if (SucursalCatalogoSeleccionada == null || string.IsNullOrWhiteSpace(NombreProductoEdicion) || !decimal.TryParse(PrecioProductoEdicion, out decimal precio) || CategoriaIdEdicion == Guid.Empty)
            { MessageBox.Show("Datos inválidos."); return; }

            if (ProductoSeleccionado == null)
                await _productoRepo.InsertarAsync(new Producto { Id = Guid.NewGuid(), Nombre = NombreProductoEdicion, Precio = precio, CategoriaId = CategoriaIdEdicion, SucursalId = SucursalCatalogoSeleccionada.Value, Activo = true });
            else
            {
                ProductoSeleccionado.Nombre = NombreProductoEdicion;
                ProductoSeleccionado.Precio = precio;
                ProductoSeleccionado.CategoriaId = CategoriaIdEdicion;
                await _productoRepo.ActualizarAsync(ProductoSeleccionado);
            }
            await CargarDatosSucursalInternosAsync(SucursalCatalogoSeleccionada.Value);
            MessageBox.Show("Producto guardado.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        private void LimpiarProducto() { ProductoSeleccionado = null; NombreProductoEdicion = ""; PrecioProductoEdicion = ""; CategoriaIdEdicion = Guid.Empty; }
        private async Task GuardarCategoria()
        {
            if (SucursalCatalogoSeleccionada == null || string.IsNullOrWhiteSpace(NombreCategoriaEdicion)) return;
            if (CategoriaSeleccionada == null)
                await _categoriaRepo.InsertarAsync(new Categoria { Id = Guid.NewGuid(), Nombre = NombreCategoriaEdicion, SucursalId = SucursalCatalogoSeleccionada.Value, Activo = true });
            else
            {
                CategoriaSeleccionada.Nombre = NombreCategoriaEdicion;
                await _categoriaRepo.ActualizarAsync(CategoriaSeleccionada);
            }
            await CargarDatosSucursalInternosAsync(SucursalCatalogoSeleccionada.Value);
            MessageBox.Show("Categoría guardada.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        private void LimpiarCategoria() { CategoriaSeleccionada = null; NombreCategoriaEdicion = ""; }
        #endregion

        #region Operaciones Sucursal
        private async Task AnularOrden()
        {
            if (OrdenSeleccionada == null || OrdenSeleccionada.Estado == "Anulado" || SucursalCatalogoSeleccionada == null) return;
            if (MessageBox.Show($"¿Anular la orden por Bs. {OrdenSeleccionada.Total}?", "Confirmar", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                await _ventaRepo.AnularOrdenAsync(OrdenSeleccionada.Id, "Anulado por Administrador", _adminId);
                await CargarDatosSucursalInternosAsync(SucursalCatalogoSeleccionada.Value);
                MessageBox.Show("Orden anulada correctamente.");
            }
        }
        private async Task CerrarTurno()
        {
            if (TurnoSeleccionado == null || TurnoSeleccionado.Estado == "Cerrada" || SucursalCatalogoSeleccionada == null) return;
            await _ventaRepo.CerrarTurnoCajaAsync(TurnoSeleccionado.Id, TurnoSeleccionado.MontoInicial + 500m);
            await CargarDatosSucursalInternosAsync(SucursalCatalogoSeleccionada.Value);
            MessageBox.Show("Turno cerrado.");
        }
        #endregion

        private void CerrarSesion()
        {
            if (MessageBox.Show("¿Cerrar sesión?", "Confirmar", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                var loginView = new LoginView { DataContext = new LoginViewModel(new UsuarioRepository(_db), _db) };
                loginView.Show();
                foreach (Window window in Application.Current.Windows)
                {
                    if (window is AdminPanelView) { window.Close(); break; }
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}