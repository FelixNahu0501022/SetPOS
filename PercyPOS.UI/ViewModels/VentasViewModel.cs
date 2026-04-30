using System;
using System.Collections.Generic; // Para List<>
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using PercyPOS.Core.Models;
using PercyPOS.Core.Repositories;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.IO; // Para manejar archivos físicos
using System.Text.Json; // Para transformar objetos a JSON

namespace PercyPOS.UI.ViewModels
{
    public class VentasViewModel : INotifyPropertyChanged
    {
        private readonly VentaRepository _ventaRepo;
        private readonly ProductoRepository _productoRepo;
        private readonly Guid _sucursalId;
        private readonly Guid _usuarioId;
        private readonly Guid _turnoCajaId;

        public ObservableCollection<Producto> ProductosMenu { get; set; } = new();
        public ObservableCollection<DetalleOrden> DetallesPedido { get; set; } = new();

        private DetalleOrden? _itemSeleccionadoPedido;
        public DetalleOrden? ItemSeleccionadoPedido
        {
            get => _itemSeleccionadoPedido;
            set { _itemSeleccionadoPedido = value; OnPropertyChanged(); }
        }

        public ICommand EliminarItemCommand { get; }
        public ICommand CerrarSesionCommand { get; }
        public ICommand SincronizarCommand { get; } // <-- NUEVO: Comando para subir datos

        private Producto? _productoSeleccionado;
        public Producto? ProductoSeleccionado
        {
            get => _productoSeleccionado;
            set { _productoSeleccionado = value; OnPropertyChanged(); }
        }

        private int _cantidad = 1;
        public int Cantidad
        {
            get => _cantidad;
            set { _cantidad = value; OnPropertyChanged(); }
        }

        private decimal _total;
        public decimal Total { get => _total; set { _total = value; OnPropertyChanged(); } }

        private decimal _dineroRecibido;
        public decimal DineroRecibido
        {
            get => _dineroRecibido;
            set
            {
                _dineroRecibido = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Vuelto));
            }
        }

        public decimal Vuelto => DineroRecibido >= Total ? DineroRecibido - Total : 0;

        public ICommand AgregarComando { get; }
        public ICommand CobrarComando { get; }

        public VentasViewModel(VentaRepository ventaRepo, ProductoRepository productoRepo, Guid sucursalId, Guid usuarioId, Guid turnoCajaId)
        {
            CerrarSesionCommand = new RelayCommand(_ => CerrarSesion());
            EliminarItemCommand = new RelayCommand(_ => EliminarItem());
            SincronizarCommand = new RelayCommand(async _ => await SincronizarVentasOffline()); // <-- Inicializado

            _ventaRepo = ventaRepo;
            _productoRepo = productoRepo;
            _sucursalId = sucursalId;
            _usuarioId = usuarioId;
            _turnoCajaId = turnoCajaId;

            AgregarComando = new RelayCommand(_ => AgregarAlPedido());
            CobrarComando = new RelayCommand(async _ => await CobrarPedido());

            _ = CargarMenuAsync();
        }

        private async Task CargarMenuAsync()
        {
            var prods = await _productoRepo.ObtenerPorSucursalAsync(_sucursalId);
            foreach (var p in prods) ProductosMenu.Add(p);
        }

        private void AgregarAlPedido()
        {
            if (ProductoSeleccionado == null || Cantidad <= 0) return;

            var itemExistente = DetallesPedido.FirstOrDefault(d => d.ProductoId == ProductoSeleccionado.Id);
            if (itemExistente != null)
            {
                itemExistente.Cantidad += Cantidad;
                itemExistente.Subtotal = itemExistente.Cantidad * itemExistente.PrecioUnitario;

                var index = DetallesPedido.IndexOf(itemExistente);
                DetallesPedido.RemoveAt(index);
                DetallesPedido.Insert(index, itemExistente);
            }
            else
            {
                DetallesPedido.Add(new DetalleOrden
                {
                    ProductoId = ProductoSeleccionado.Id,
                    ProductoNombre = ProductoSeleccionado.Nombre,
                    Cantidad = Cantidad,
                    PrecioUnitario = ProductoSeleccionado.Precio,
                    Subtotal = Cantidad * ProductoSeleccionado.Precio
                });
            }

            CalcularTotal();
            Cantidad = 1;
            ProductoSeleccionado = null; // Limpiar selección para evitar que "Enter" lo vuelva a agregar accidentalmente
        }

        private void EliminarItem()
        {
            if (ItemSeleccionadoPedido != null)
            {
                DetallesPedido.Remove(ItemSeleccionadoPedido);
                CalcularTotal();
            }
        }

        private void CalcularTotal()
        {
            Total = DetallesPedido.Sum(d => d.Subtotal);
            OnPropertyChanged(nameof(Vuelto));
        }

        private async Task CobrarPedido()
        {
            if (!DetallesPedido.Any())
            {
                MessageBox.Show("El pedido está vacío.");
                return;
            }

            if (DineroRecibido < Total)
            {
                MessageBox.Show("El dinero recibido es menor al total.");
                return;
            }

            var nuevaOrden = new Orden
            {
                Id = Guid.NewGuid(),
                SucursalId = _sucursalId,
                UsuarioId = _usuarioId,
                TurnoCajaId = _turnoCajaId,
                Total = Total,
                DineroRecibido = DineroRecibido,
                Vuelto = Vuelto,
                Detalles = DetallesPedido.ToList()
            };

            try
            {
                // INTENTO DE GUARDAR EN LA NUBE
                await _ventaRepo.InsertarVentaTransaccionalAsync(nuevaOrden);
                ImprimirTicketLocal();
                MessageBox.Show($"Venta en Nube registrada con éxito.\nVuelto: Bs. {Vuelto:N2}", "Nube Conectada", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception) // <-- SI FALLA EL INTERNET, ENTRA AQUÍ
            {
                // MODO OFFLINE ACTIVADO
                GuardarVentaLocalJSON(nuevaOrden);
                ImprimirTicketLocal();
                MessageBox.Show($"Sin conexión a Internet.\nVenta guardada de forma LOCAL (Modo Offline).\nVuelto: Bs. {Vuelto:N2}", "Alerta de Red", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            // Limpiamos siempre, haya habido internet o no
            DetallesPedido.Clear();
            Total = 0;
            DineroRecibido = 0;
        }

        // --- LÓGICA DE ARCHIVOS JSON (MODO OFFLINE) ---
        private void GuardarVentaLocalJSON(Orden orden)
        {
            string archivo = "VentasOffline.json";
            List<Orden> ordenesPendientes = new List<Orden>();

            if (File.Exists(archivo))
            {
                string jsonLeido = File.ReadAllText(archivo);
                ordenesPendientes = JsonSerializer.Deserialize<List<Orden>>(jsonLeido) ?? new List<Orden>();
            }

            ordenesPendientes.Add(orden);
            File.WriteAllText(archivo, JsonSerializer.Serialize(ordenesPendientes));
        }

        private async Task SincronizarVentasOffline()
        {
            string archivo = "VentasOffline.json";

            if (!File.Exists(archivo))
            {
                MessageBox.Show("No hay ventas offline pendientes de sincronizar.", "Sincronización", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string json = File.ReadAllText(archivo);
            var ordenesPendientes = JsonSerializer.Deserialize<List<Orden>>(json) ?? new List<Orden>();

            if (!ordenesPendientes.Any()) return;

            int exito = 0;
            var ordenesFallidas = new List<Orden>();

            foreach (var orden in ordenesPendientes)
            {
                try
                {
                    // Intentamos subirlas a la nube
                    await _ventaRepo.InsertarVentaTransaccionalAsync(orden);
                    exito++;
                }
                catch
                {
                    // Si el internet sigue cortado, la guardamos de nuevo para intentar después
                    ordenesFallidas.Add(orden);
                }
            }

            if (ordenesFallidas.Any())
            {
                File.WriteAllText(archivo, JsonSerializer.Serialize(ordenesFallidas));
                MessageBox.Show($"Se sincronizaron {exito} ventas.\nNo se pudieron subir {ordenesFallidas.Count} porque la red sigue inestable.", "Sincronización Parcial", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                File.Delete(archivo);
                MessageBox.Show($"¡Sincronización exitosa!\n{exito} ventas locales fueron subidas a la Nube.", "Sincronización Completa", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ImprimirTicketLocal()
        {
            PrintDialog printDialog = new PrintDialog();
            if (printDialog.ShowDialog() == true)
            {
                FlowDocument doc = new FlowDocument();
                doc.PagePadding = new Thickness(10);
                doc.ColumnWidth = printDialog.PrintableAreaWidth;
                doc.FontFamily = new FontFamily("Consolas");

                doc.Blocks.Add(new Paragraph(new Run("POLLOS GUSFTOFF")) { FontSize = 18, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center });
                doc.Blocks.Add(new Paragraph(new Run("Comida rápida y deliciosa")) { FontSize = 12, TextAlignment = TextAlignment.Center });
                doc.Blocks.Add(new Paragraph(new Run($"Fecha: {DateTime.Now:dd/MM/yyyy HH:mm}")) { FontSize = 12 });
                doc.Blocks.Add(new Paragraph(new Run("----------------------------------------")));

                foreach (var item in DetallesPedido)
                {
                    doc.Blocks.Add(new Paragraph(new Run($"{item.Cantidad}x {item.ProductoNombre}")) { Margin = new Thickness(0) });
                    doc.Blocks.Add(new Paragraph(new Run($"   Subtotal: Bs. {item.Subtotal:N2}")) { Margin = new Thickness(0, 0, 0, 5) });
                }

                doc.Blocks.Add(new Paragraph(new Run("----------------------------------------")));
                doc.Blocks.Add(new Paragraph(new Run($"TOTAL A PAGAR: Bs. {Total:N2}")) { FontWeight = FontWeights.Bold, FontSize = 14 });
                doc.Blocks.Add(new Paragraph(new Run($"Efectivo Recibido: Bs. {DineroRecibido:N2}")));
                doc.Blocks.Add(new Paragraph(new Run($"VUELTO: Bs. {Vuelto:N2}")) { FontWeight = FontWeights.Bold });
                doc.Blocks.Add(new Paragraph(new Run("----------------------------------------")));
                doc.Blocks.Add(new Paragraph(new Run("¡Gracias por su preferencia!")) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 10, 0, 0) });

                IDocumentPaginatorSource idpSource = doc;
                printDialog.PrintDocument(idpSource.DocumentPaginator, "Ticket de Venta PercyPOS");
            }
        }

        private void CerrarSesion()
        {
            var resultado = MessageBox.Show("¿Está seguro que desea cerrar su sesión?", "Cerrar Sesión", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (resultado == MessageBoxResult.Yes)
            {
                var loginVM = new LoginViewModel(new UsuarioRepository(((VentaRepository)_ventaRepo)._db), ((VentaRepository)_ventaRepo)._db);
                var loginView = new Views.LoginView { DataContext = loginVM };
                loginView.Show();

                foreach (Window window in Application.Current.Windows)
                {
                    if (window is Views.VentasView) { window.Close(); break; }
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}