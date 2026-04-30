using System;

namespace PercyPOS.Core.Models
{
    public class DetalleOrden
    {
        public Guid Id { get; set; }
        public Guid OrdenId { get; set; }
        public Guid ProductoId { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }

        // Propiedad auxiliar para mostrar en la grilla de la UI
        public string? ProductoNombre { get; set; }
    }
}