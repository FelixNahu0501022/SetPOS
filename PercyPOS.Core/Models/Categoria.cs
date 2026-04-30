using System;

namespace PercyPOS.Core.Models
{
    public class Categoria
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public Guid SucursalId { get; set; }
        public bool Activo { get; set; }
    }
}