using System;

namespace PercyPOS.Core.Models
{
    public class Sucursal
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty; // <-- Solución aplicada
        public string Direccion { get; set; } = string.Empty; // <-- Solución aplicada
        public bool Activo { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}