using System;

namespace PercyPOS.Core.Models
{
    public class TurnoCaja
    {
        public Guid Id { get; set; }
        public Guid SucursalId { get; set; }
        public Guid UsuarioId { get; set; }
        public DateTime FechaApertura { get; set; }
        public decimal MontoInicial { get; set; }
        public DateTime? FechaCierre { get; set; }
        public decimal? MontoFinalSistema { get; set; }
        public decimal? MontoFinalDeclarado { get; set; }
        public string Estado { get; set; } = "Abierta";
    }
}