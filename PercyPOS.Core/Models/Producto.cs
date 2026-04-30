using System;

namespace PercyPOS.Core.Models
{
    public class Producto
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public Guid CategoriaId { get; set; }
        public Guid SucursalId { get; set; }
        public bool Activo { get; set; }
        public string? CategoriaNombre { get; set; }
    }
}