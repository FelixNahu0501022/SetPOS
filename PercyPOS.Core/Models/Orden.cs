using System;
using System.Collections.Generic;

namespace PercyPOS.Core.Models
{
    public class Orden
    {
        public Guid Id { get; set; }
        public Guid TurnoCajaId { get; set; }
        public Guid SucursalId { get; set; }
        public Guid UsuarioId { get; set; }
        public DateTime Fecha { get; set; } = DateTime.Now;
        public decimal Total { get; set; }
        public decimal DineroRecibido { get; set; }
        public decimal Vuelto { get; set; }
        public string Estado { get; set; } = "Pagado";
        public string? MotivoAnulacion { get; set; }
        public Guid? AnuladoPorUsuarioId { get; set; }

        // Propiedad vital para agrupar todo el pedido en C#
        public List<DetalleOrden> Detalles { get; set; } = new();
    }
}