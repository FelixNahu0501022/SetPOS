using System;

namespace PercyPOS.Core.Models
{
    public class Usuario
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public Guid RolId { get; set; }
        public Guid? SucursalId { get; set; } // Opcional para Admin Global
        public bool Activo { get; set; }
        public DateTime CreatedAt { get; set; }

        // Propiedades de navegación opcionales para facilitar el uso en la UI
        public string? RolNombre { get; set; }
        public string? SucursalNombre { get; set; }
    }
}