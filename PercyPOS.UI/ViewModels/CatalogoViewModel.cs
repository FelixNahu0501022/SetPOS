using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using PercyPOS.Core.Models;
using PercyPOS.Core.Repositories;
using PercyPOS.UI.Views; // <-- ESTA ES LA LÍNEA QUE FALTABA

namespace PercyPOS.UI.ViewModels
{
    public class CatalogoViewModel : INotifyPropertyChanged
    {
        private readonly ProductoRepository _productoRepo;
        private readonly CategoriaRepository _categoriaRepo;
        private readonly Guid _sucursalId;

        // --- PROPIEDADES DE PRODUCTOS ---
        public ObservableCollection<Producto> Productos { get; set; } = new();

        private Producto? _productoSeleccionado;
        public Producto? ProductoSeleccionado
        {
            get => _productoSeleccionado;
            set { _productoSeleccionado = value; if (value != null) CargarDatosEdicionProducto(value); OnPropertyChanged(); }
        }

        private string _nombreEdicion = string.Empty;
        public string NombreEdicion { get => _nombreEdicion; set { _nombreEdicion = value; OnPropertyChanged(); } }

        private decimal _precioEdicion;
        public decimal PrecioEdicion { get => _precioEdicion; set { _precioEdicion = value; OnPropertyChanged(); } }

        private Guid _categoriaIdEdicion;
        public Guid CategoriaIdEdicion { get => _categoriaIdEdicion; set { _categoriaIdEdicion = value; OnPropertyChanged(); } }

        // --- PROPIEDADES DE CATEGORÍAS ---
        public ObservableCollection<Categoria> Categorias { get; set; } = new();

        private Categoria? _categoriaSeleccionada;
        public Categoria? CategoriaSeleccionada
        {
            get => _categoriaSeleccionada;
            set { _categoriaSeleccionada = value; if (value != null) NombreCategoriaEdicion = value.Nombre; OnPropertyChanged(); }
        }

        private string _nombreCategoriaEdicion = string.Empty;
        public string NombreCategoriaEdicion { get => _nombreCategoriaEdicion; set { _nombreCategoriaEdicion = value; OnPropertyChanged(); } }

        // --- COMANDOS ---
        public ICommand GuardarCommand { get; }
        public ICommand EliminarCommand { get; }
        public ICommand LimpiarCommand { get; }

        public ICommand GuardarCategoriaCommand { get; }
        public ICommand EliminarCategoriaCommand { get; }
        public ICommand LimpiarCategoriaCommand { get; }

        public ICommand CerrarSesionCommand { get; }

        public CatalogoViewModel(ProductoRepository productoRepo, CategoriaRepository categoriaRepo, Guid sucursalId)
        {
            _productoRepo = productoRepo;
            _categoriaRepo = categoriaRepo;
            _sucursalId = sucursalId;

            GuardarCommand = new RelayCommand(async _ => await GuardarProducto());
            EliminarCommand = new RelayCommand(async _ => await EliminarProducto());
            LimpiarCommand = new RelayCommand(_ => LimpiarFormularioProducto());

            GuardarCategoriaCommand = new RelayCommand(async _ => await GuardarCategoria());
            EliminarCategoriaCommand = new RelayCommand(async _ => await EliminarCategoria());
            LimpiarCategoriaCommand = new RelayCommand(_ => LimpiarFormularioCategoria());

            CerrarSesionCommand = new RelayCommand(_ => CerrarSesion());

            _ = CargarDatosAsync();
        }

        private async Task CargarDatosAsync()
        {
            var cats = await _categoriaRepo.ObtenerPorSucursalAsync(_sucursalId);
            Categorias.Clear();
            foreach (var c in cats) Categorias.Add(c);

            var prods = await _productoRepo.ObtenerPorSucursalAsync(_sucursalId);
            Productos.Clear();
            foreach (var p in prods) Productos.Add(p);
        }

        // --- LÓGICA PRODUCTOS ---
        private void CargarDatosEdicionProducto(Producto p)
        {
            NombreEdicion = p.Nombre;
            PrecioEdicion = p.Precio;
            CategoriaIdEdicion = p.CategoriaId;
        }

        private async Task GuardarProducto()
        {
            if (string.IsNullOrEmpty(NombreEdicion) || CategoriaIdEdicion == Guid.Empty)
            {
                MessageBox.Show("Complete el nombre y la categoría.");
                return;
            }

            if (ProductoSeleccionado == null)
            {
                await _productoRepo.InsertarAsync(new Producto { Nombre = NombreEdicion, Precio = PrecioEdicion, CategoriaId = CategoriaIdEdicion, SucursalId = _sucursalId });
            }
            else
            {
                ProductoSeleccionado.Nombre = NombreEdicion;
                ProductoSeleccionado.Precio = PrecioEdicion;
                ProductoSeleccionado.CategoriaId = CategoriaIdEdicion;
                await _productoRepo.ActualizarAsync(ProductoSeleccionado);
            }

            await CargarDatosAsync();
            LimpiarFormularioProducto();
        }

        private async Task EliminarProducto()
        {
            if (ProductoSeleccionado == null) return;
            var result = MessageBox.Show("¿Eliminar este producto?", "Confirmar", MessageBoxButton.YesNo);
            if (result == MessageBoxResult.Yes)
            {
                await _productoRepo.EliminarAsync(ProductoSeleccionado.Id);
                await CargarDatosAsync();
                LimpiarFormularioProducto();
            }
        }

        private void LimpiarFormularioProducto()
        {
            ProductoSeleccionado = null;
            NombreEdicion = string.Empty;
            PrecioEdicion = 0;
            CategoriaIdEdicion = Guid.Empty;
        }

        // --- LÓGICA CATEGORÍAS ---
        private async Task GuardarCategoria()
        {
            if (string.IsNullOrEmpty(NombreCategoriaEdicion))
            {
                MessageBox.Show("Ingrese un nombre para la categoría.");
                return;
            }

            if (CategoriaSeleccionada == null)
            {
                await _categoriaRepo.InsertarAsync(new Categoria { Nombre = NombreCategoriaEdicion, SucursalId = _sucursalId });
            }
            else
            {
                CategoriaSeleccionada.Nombre = NombreCategoriaEdicion;
                await _categoriaRepo.ActualizarAsync(CategoriaSeleccionada);
            }

            await CargarDatosAsync();
            LimpiarFormularioCategoria();
        }

        private async Task EliminarCategoria()
        {
            if (CategoriaSeleccionada == null) return;

            if (Productos.Any(p => p.CategoriaId == CategoriaSeleccionada.Id))
            {
                MessageBox.Show("No puede eliminar esta categoría porque tiene productos asignados. Reasigne o elimine los productos primero.", "Acción Bloqueada", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show("¿Eliminar esta categoría?", "Confirmar", MessageBoxButton.YesNo);
            if (result == MessageBoxResult.Yes)
            {
                await _categoriaRepo.EliminarAsync(CategoriaSeleccionada.Id);
                await CargarDatosAsync();
                LimpiarFormularioCategoria();
            }
        }

        private void LimpiarFormularioCategoria()
        {
            CategoriaSeleccionada = null;
            NombreCategoriaEdicion = string.Empty;
        }

        // --- LÓGICA SEGURIDAD ---
        private void CerrarSesion()
        {
            var resultado = MessageBox.Show("¿Está seguro que desea cerrar su sesión?", "Cerrar Sesión", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (resultado == MessageBoxResult.Yes)
            {
                var loginVM = new LoginViewModel(new UsuarioRepository(_productoRepo._db), _productoRepo._db);
                var loginView = new LoginView { DataContext = loginVM };
                loginView.Show();

                foreach (Window window in Application.Current.Windows)
                {
                    if (window is CatalogoView) { window.Close(); break; }
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}